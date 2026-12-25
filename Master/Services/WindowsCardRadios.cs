using System.Runtime.InteropServices;

namespace Master.Services;

// The interfaces and vtable slots are defined in windows.devices.radios.h and asyncinfo.h.
internal static class WindowsCardRadios
{
    internal enum Kind { Wifi = 1, Bluetooth = 3 }
    private enum State { Unknown, On, Off, Disabled }
    private enum Access { Allowed = 1 }
    private static readonly Guid RadioStatics = new("5fb6a12e-67cb-46ae-aae9-65919f86eff4");
    private static readonly Guid AsyncInfo = new("00000036-0000-0000-C000-000000000046");
    private static readonly SemaphoreSlim ChangeLock = new(1, 1);
    private static bool _permissionGranted;

    [DllImport("combase.dll")] private static extern int RoInitialize(int kind);
    [DllImport("combase.dll")] private static extern void RoUninitialize();
    [DllImport("combase.dll", CharSet = CharSet.Unicode)]
    private static extern int WindowsCreateString(string source, int length, out nint text);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(nint text);
    [DllImport("combase.dll")] private static extern int RoGetActivationFactory(nint name, in Guid iid, out nint result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadReference(nint self, out nint result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int ReadNumber(nint self, out int result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int IndexedReference(nint self, int index, out nint result);

    internal static Task<bool?> ReadAsync(Kind kind) => Task.Run(() => WithRadios(kind, toggle: false));

    internal static async Task<bool> ToggleAsync(Kind kind)
    {
        await ChangeLock.WaitAsync();
        try
        {
            if (!_permissionGranted)
            {
                // Begin the consent request on the UI thread. Its completion is asynchronous.
                using var apartment = new Apartment(0);
                using var factory = Activate();
                using var operation = Reference(factory, 9);
                using var info = operation.Query(AsyncInfo);
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                while (Number(info, 7) == 0)
                    await Task.Delay(60, timeout.Token);
                _permissionGranted = (Access)Number(operation, 8) == Access.Allowed;
            }

            return _permissionGranted && await Task.Run(() => WithRadios(kind, toggle: true)) == true;
        }
        finally { ChangeLock.Release(); }
    }

    private static bool? WithRadios(Kind kind, bool toggle)
    {
        using var apartment = new Apartment(1);
        using var factory = Activate();
        using var read = Reference(factory, 6);
        Wait(read);
        using var collection = Reference(read, 8);
        int count = Number(collection, 7);
        var matches = new List<(ComRef Radio, State State)>();

        try
        {
            for (int index = 0; index < count; index++)
            {
                using var radio = Indexed(collection, 6, index);
                if ((Kind)Number(radio, 11) == kind)
                    {
                    var state = (State)Number(radio, 9);
                    matches.Add((radio.Duplicate(), state));
                }
            }

            bool on = matches.Any(entry => entry.State == State.On);
            if (!toggle) return matches.Any(entry => entry.State is State.On or State.Off) ? on : null;

            var source = on ? State.On : State.Off;
            bool succeeded = false;
            foreach (var entry in matches.Where(entry => entry.State == source))
            {
                using var change = Indexed(entry.Radio, 6, (int)(on ? State.Off : State.On));
                Wait(change);
                succeeded |= (Access)Number(change, 8) == Access.Allowed;
            }
            return succeeded;
        }
        finally
        {
            foreach (var entry in matches) entry.Radio.Dispose();
        }
    }

    private static void Wait(ComRef operation)
    {
        using var info = operation.Query(AsyncInfo);
        var deadline = Environment.TickCount64 + 5000;
        while (Number(info, 7) == 0)
        {
            if (Environment.TickCount64 >= deadline) throw new TimeoutException();
            Thread.Sleep(40);
        }
    }

    private static ComRef Activate()
    {
        const string name = "Windows.Devices.Radios.Radio";
        Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out nint text));
        try
        {
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(text, RadioStatics, out nint factory));
            return new ComRef(factory);
        }
        finally { WindowsDeleteString(text); }
    }

    private static ComRef Reference(ComRef source, int slot)
    {
        Marshal.ThrowExceptionForHR(source.Method<ReadReference>(slot)(source.Pointer, out nint result));
        return new ComRef(result);
    }

    private static ComRef Indexed(ComRef source, int slot, int index)
    {
        Marshal.ThrowExceptionForHR(source.Method<IndexedReference>(slot)(source.Pointer, index, out nint result));
        return new ComRef(result);
    }

    private static int Number(ComRef source, int slot)
    {
        Marshal.ThrowExceptionForHR(source.Method<ReadNumber>(slot)(source.Pointer, out int result));
        return result;
    }

    private sealed class Apartment : IDisposable
    {
        private readonly int _result;
        internal Apartment(int kind)
        {
            _result = RoInitialize(kind);
            const int alreadyInitializedInOtherMode = unchecked((int)0x80010106);
            if (_result != alreadyInitializedInOtherMode) Marshal.ThrowExceptionForHR(_result);
        }
        public void Dispose() { if (_result >= 0) RoUninitialize(); }
    }

    private sealed class ComRef : IDisposable
    {
        internal nint Pointer { get; }
        internal ComRef(nint pointer) => Pointer = pointer != 0 ? pointer : throw new InvalidOperationException();
        internal T Method<T>(int slot) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(Pointer), slot * nint.Size));
        internal ComRef Query(Guid iid)
        {
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(Pointer, in iid, out nint result));
            return new ComRef(result);
        }
        internal ComRef Duplicate()
        {
            Marshal.AddRef(Pointer);
            return new ComRef(Pointer);
        }
        public void Dispose() => Marshal.Release(Pointer);
    }
}
