using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Master.Services;

internal static class WindowsMediaPlayback
{
    // ABI from Windows.Media.Control in the Windows SDK. These WinRT interfaces are available from build 17763.
    private const string ManagerClass = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";
    private static readonly Guid ManagerStatics = new("2050c4ee-11a0-57de-aed7-c97c70338245");
    private static readonly Guid AsyncInfo = new("00000036-0000-0000-c000-000000000046");

    public static Task<MediaPlayback?> ReadAsync() => Task.Run(() => WithSession(null, Read));

    public static Task<bool> SendAsync(string sessionId, MediaCommand command) =>
        Task.Run(() => WithSession(sessionId, session => Send(session, command)));

    private static T? WithSession<T>(string? sessionId, Func<ComReference, T> action)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return default;
        int initialized = RoInitialize(1);
        if (initialized < 0) return default;
        try
        {
            Marshal.ThrowExceptionForHR(WindowsCreateString(ManagerClass, (uint)ManagerClass.Length, out nint className));
            using var classString = new WinRtString(className);
            var factoryId = ManagerStatics;
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(classString.Value, ref factoryId, out nint address));
            using var factory = new ComReference(address);
            using var request = factory.Object(6);
            using var manager = Result(request);
            if (!manager.Exists) return default;

            using var current = manager.Object(6);
            bool useCurrent = Matches(current);
            if (useCurrent && (sessionId != null || IsPlaying(current))) return action(current);
            using var sessions = manager.Object(7);
            if (!sessions.Exists) return useCurrent ? action(current) : default;

            uint count = sessions.Read<uint>(7);
            uint? fallback = null;
            for (uint i = 0; i < count; i++)
            {
                using var session = sessions.ObjectAt(6, i);
                if (!Matches(session)) continue;
                if (sessionId != null || IsPlaying(session)) return action(session);
                fallback ??= i;
            }
            if (useCurrent) return action(current);
            if (fallback is uint index)
            {
                using var session = sessions.ObjectAt(6, index);
                return session.Exists ? action(session) : default;
            }
            return default;

            bool Matches(ComReference session)
            {
                if (!session.Exists) return false;
                string id = session.String(6);
                return (sessionId == null || id == sessionId) && Identify(id) != null;
            }
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or TimeoutException)
        {
            Debug.WriteLine($"[Media Widget] {ex.Message}");
            return default;
        }
        finally { RoUninitialize(); }
    }

    private static bool IsPlaying(ComReference session)
    {
        using var info = session.Object(9);
        return info.Read<int>(7) == 4;
    }

    internal static MediaPlayerSource? Identify(string id)
    {
        var executable = System.IO.Path.GetFileName(id);
        if (executable.Equals("vlc.exe", StringComparison.OrdinalIgnoreCase) || id.Equals("VLC", StringComparison.OrdinalIgnoreCase) ||
            id.StartsWith("VideoLAN.VLC", StringComparison.OrdinalIgnoreCase)) return MediaPlayerSource.Vlc;
        if (id.StartsWith("Microsoft.ZuneMusic_", StringComparison.OrdinalIgnoreCase) || id.StartsWith("Microsoft.MediaPlayer_", StringComparison.OrdinalIgnoreCase) ||
            id.Equals("Microsoft.ZuneMusic", StringComparison.OrdinalIgnoreCase) || executable.Equals("wmplayer.exe", StringComparison.OrdinalIgnoreCase))
            return MediaPlayerSource.WindowsMediaPlayer;
        return null;
    }

    private static MediaPlayback Read(ComReference session)
    {
        using var info = session.Object(9);
        using var controls = info.Object(6);
        int status = info.Read<int>(7);
        using var propertiesRequest = session.Object(7);
        using var properties = Result(propertiesRequest);
        using var timeline = session.Object(8);
        long start = timeline.Read<long>(6), end = timeline.Read<long>(7), position = timeline.Read<long>(10);
        var state = status switch { 4 => MediaPlaybackState.Playing, 5 => MediaPlaybackState.Paused, _ => MediaPlaybackState.Stopped };
        if (state == MediaPlaybackState.Playing)
        {
            long elapsed = DateTime.UtcNow.ToFileTimeUtc() - timeline.Read<long>(11);
            if (elapsed > 0 && elapsed < TimeSpan.TicksPerDay) position += elapsed;
        }

        MediaControls allowed = MediaControls.None;
        if (controls.Flag(6)) allowed |= MediaControls.Play;
        if (controls.Flag(7)) allowed |= MediaControls.Pause;
        if (controls.Flag(8) || controls.Flag(20) && (controls.Flag(7) || state == MediaPlaybackState.Paused)) allowed |= MediaControls.Stop;
        if (controls.Flag(12)) allowed |= MediaControls.Next;
        if (controls.Flag(13)) allowed |= MediaControls.Previous;
        string id = session.String(6);
        return new MediaPlayback(properties.String(6), properties.String(9), state,
            Math.Max(0, (position - start) / (double)TimeSpan.TicksPerSecond), Math.Max(0, (end - start) / (double)TimeSpan.TicksPerSecond),
            allowed, Identify(id) ?? MediaPlayerSource.WindowsMediaPlayer, id);
    }

    private static bool Send(ComReference session, MediaCommand command)
    {
        int slot = command switch { MediaCommand.Play => 10, MediaCommand.Pause => 11, MediaCommand.Stop => 12,
            MediaCommand.Next => 16, _ => 17 };
        using var info = session.Object(9);
        using var controls = info.Object(6);
        if (command != MediaCommand.Stop || controls.Flag(8))
        {
            using var operation = session.Object(slot);
            if (Await(operation) && operation.Read<byte>(8) != 0) return true;
        }
        if (command != MediaCommand.Stop || !controls.Flag(20)) return false;
        if (info.Read<int>(7) != 5)
        {
            if (!controls.Flag(7)) return false;
            using var pause = session.Object(11);
            if (!Await(pause) || pause.Read<byte>(8) == 0) return false;
        }
        using var timeline = session.Object(8);
        using var seek = session.ObjectAt(24, Math.Max(timeline.Read<long>(6), timeline.Read<long>(8)));
        return Await(seek) && seek.Read<byte>(8) != 0;
    }

    private static ComReference Result(ComReference operation) => Await(operation) ? operation.Object(8) : new ComReference(0);

    private static bool Await(ComReference operation)
    {
        if (!operation.Exists) return false;
        var iid = AsyncInfo;
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(operation.Value, in iid, out nint pointer));
        using var info = new ComReference(pointer);
        long start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < 800)
        {
            int state = info.Read<int>(7);
            if (state != 0) return state == 1;
            Thread.Sleep(8);
        }
        info.Invoke(9);
        return false;
    }

    private sealed class ComReference(nint value) : IDisposable
    {
        public nint Value { get; private set; } = value;
        public bool Exists => Value != 0;

        public T Read<T>(int index) where T : struct
        {
            if (!Exists) return default;
            nint slot = Address(index);
            object result;
            // WinRT boolean is one byte, rather than the four-byte Win32 BOOL.
            if (typeof(T) == typeof(byte)) { Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetByte>(slot)(Value, out byte b)); result = b; }
            else if (typeof(T) == typeof(int)) { Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetInt>(slot)(Value, out int i)); result = i; }
            else if (typeof(T) == typeof(uint)) { Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetUInt>(slot)(Value, out uint u)); result = u; }
            else if (typeof(T) == typeof(long)) { Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetLong>(slot)(Value, out long l)); result = l; }
            else throw new NotSupportedException(typeof(T).Name);
            return (T)result;
        }

        public bool Flag(int index) => Read<byte>(index) != 0;

        private nint Address(int index) => Marshal.ReadIntPtr(Marshal.ReadIntPtr(Value), index * IntPtr.Size);

        public ComReference Object(int index) => new(Pointer(index));

        public ComReference ObjectAt(int index, uint argument)
        {
            if (!Exists) return new(0);
            Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetAt>(Address(index))(Value, argument, out nint result));
            return new(result);
        }

        public ComReference ObjectAt(int index, long argument)
        {
            if (!Exists) return new(0);
            Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetWithLong>(Address(index))(Value, argument, out nint result));
            return new(result);
        }

        public string String(int index)
        {
            using var text = new WinRtString(Pointer(index));
            if (text.Value == 0) return "";
            nint raw = WindowsGetStringRawBuffer(text.Value, out uint length);
            return Marshal.PtrToStringUni(raw, checked((int)length)) ?? "";
        }

        public void Invoke(int index) => Marshal.GetDelegateForFunctionPointer<NoResult>(Address(index))(Value);
        private nint Pointer(int index)
        {
            if (!Exists) return 0;
            Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<GetPointer>(Address(index))(Value, out nint result));
            return result;
        }

        public void Dispose() { if (Exists) { Marshal.Release(Value); Value = 0; } }
    }

    private readonly struct WinRtString(nint value) : IDisposable
    {
        public nint Value { get; } = value;
        public void Dispose() { if (Value != 0) WindowsDeleteString(Value); }
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetPointer(nint self, out nint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetAt(nint self, uint index, out nint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetWithLong(nint self, long argument, out nint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetByte(nint self, out byte value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetInt(nint self, out int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetUInt(nint self, out uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetLong(nint self, out long value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int NoResult(nint self);

    [DllImport("combase.dll")] private static extern int RoInitialize(uint type);
    [DllImport("combase.dll")] private static extern void RoUninitialize();
    [DllImport("combase.dll")] private static extern int RoGetActivationFactory(nint type, ref Guid iid, out nint factory);
    [DllImport("combase.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern int WindowsCreateString(string text, uint length, out nint value);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(nint text);
    [DllImport("combase.dll")] private static extern nint WindowsGetStringRawBuffer(nint text, out uint length);
}
