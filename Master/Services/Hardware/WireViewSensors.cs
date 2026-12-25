using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Master.Services.Hardware;

internal sealed record WireViewPin(double Volts, double Amps) { public double Watts => Volts * Amps; }
internal sealed record WireViewSnapshot(double? InputTemperature, double? OutputTemperature, double? Probe1, double? Probe2,
    double AverageVolts, int FanPercent, int? CableWatts, WireViewPin[] Pins)
{
    public double Amps => Pins.Sum(pin => pin.Amps);
    public double Watts => Pins.Sum(pin => pin.Watts);
}

internal sealed class WireViewSensors : IDisposable
{
    private SafeFileHandle? _port;
    private long _retryAfter;

    public WireViewSnapshot? Read()
    {
        if (_port == null)
        {
            long now = Environment.TickCount64;
            if (now < _retryAfter) return null;
            _retryAfter = now + 5000;
            _port = FindDevice();
        }

        if (_port == null) return null;
        var sample = Query(_port, 0x04, 100) is byte[] data ? Decode(data) : null;
        if (sample == null) Disconnect();
        return sample;
    }

    public void Disconnect()
    {
        _port?.Dispose();
        _port = null;
    }

    public void Dispose() => Disconnect();

    private static SafeFileHandle? FindDevice()
    {
        try
        {
            using var usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB");
            if (usb == null) return null;
            foreach (string device in usb.GetSubKeyNames().Where(name => name.Equals("VID_0483&PID_5740", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("VID_0483&PID_5740&", StringComparison.OrdinalIgnoreCase)))
            {
                using var instances = usb.OpenSubKey(device);
                if (instances == null) continue;
                foreach (string instance in instances.GetSubKeyNames())
                {
                    using var parameters = instances.OpenSubKey(instance + @"\Device Parameters");
                    if (parameters?.GetValue("PortName") is not string portName || !portName.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ||
                        !int.TryParse(portName.AsSpan(3), out int number) || number < 1) continue;
                    var port = CreateFile(@"\\.\COM" + number, 0xC0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (!port.IsInvalid && Configure(port) && ConfirmDevice(port)) return port;
                    port.Dispose();
                }
            }
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        return null;
    }

    private static bool Configure(SafeFileHandle port)
    {
        var state = new SerialState { Length = (uint)Marshal.SizeOf<SerialState>(), BaudRate = 115200, Flags = 0x11, DataBits = 8, Xon = 0x11, Xoff = 0x13 };
        var timeouts = new SerialTimeouts { ReadConstant = 350, WriteConstant = 350 };
        return SetCommState(port, ref state) && SetCommTimeouts(port, ref timeouts);
    }

    private static bool ConfirmDevice(SafeFileHandle port)
    {
        var identity = Query(port, 0x01, 3);
        if (identity != null) return identity is [0xEF, 0x05 or 0x06, _];

        // A fresh device can emit its welcome packet when RTS is asserted.
        const uint setRts = 3, clearRts = 4;
        if (!EscapeCommFunction(port, setRts)) return false;
        var welcome = new byte[32];
        uint count;
        try { if (!ReadFile(port, welcome, 32, out count, IntPtr.Zero)) return false; }
        finally { EscapeCommFunction(port, clearRts); }
        if (count > 0 && (count != 32 || !System.Text.Encoding.ASCII.GetString(welcome).TrimEnd('\0')
            .StartsWith("Thermal Grizzly WireView Pro II", StringComparison.Ordinal))) return false;
        return Query(port, 0x01, 3) is [0xEF, 0x05 or 0x06, _];
    }

    private static byte[]? Query(SafeFileHandle port, byte command, uint length)
    {
        var result = new byte[length];
        return PurgeComm(port, 8) && WriteFile(port, [command], 1, out uint written, IntPtr.Zero) && written == 1 &&
            ReadFile(port, result, length, out uint read, IntPtr.Zero) && read == length ? result : null;
    }

    // Live sensor response documented at github.com/Gustav0ar/wireview-pro-ii/blob/main/docs/protocol.md.
    internal static WireViewSnapshot? Decode(byte[] data)
    {
        if (data.Length != 100 || data[10] > 100) return null;
        ushort Unsigned(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
        short Signed(int offset) => BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(offset));
        double? Temperature(int offset) => Signed(offset) is var value && value >= -400 && value <= 2000 ? value / 10.0 : null;
        var pins = new WireViewPin[6];
        for (int index = 0; index < pins.Length; index++)
        {
            int offset = 12 + 12 * index;
            double volts = Signed(offset) / 1000.0;
            double amps = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 4)) / 1000.0;
            if (volts is < 0 or > 18 || amps > 100) return null;
            pins[index] = new WireViewPin(volts, amps);
        }
        double average = Unsigned(92) / 1000.0;
        if (average > 18) return null;
        int? rating = data[94] switch { 0 => 600, 1 => 450, 2 => 300, 3 => 150, _ => null };
        return new WireViewSnapshot(Temperature(0), Temperature(2), Temperature(4), Temperature(6), average, data[10], rating, pins);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SerialState
    {
        public uint Length, BaudRate, Flags;
        public ushort Reserved, XonLimit, XoffLimit;
        public byte DataBits, Parity, StopBits, Xon, Xoff, Error, Eof, Event;
        public ushort Reserved2;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SerialTimeouts { public uint ReadInterval, ReadMultiplier, ReadConstant, WriteMultiplier, WriteConstant; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll")] private static extern bool SetCommState(SafeFileHandle port, ref SerialState state);
    [DllImport("kernel32.dll")] private static extern bool SetCommTimeouts(SafeFileHandle port, ref SerialTimeouts timeouts);
    [DllImport("kernel32.dll")] private static extern bool EscapeCommFunction(SafeFileHandle port, uint function);
    [DllImport("kernel32.dll")] private static extern bool PurgeComm(SafeFileHandle port, uint flags);
    [DllImport("kernel32.dll")] private static extern bool WriteFile(SafeFileHandle port, byte[] data, uint length, out uint written, IntPtr overlapped);
    [DllImport("kernel32.dll")] private static extern bool ReadFile(SafeFileHandle port, [Out] byte[] data, uint length, out uint read, IntPtr overlapped);
}
