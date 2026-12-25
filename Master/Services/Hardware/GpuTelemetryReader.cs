using System.IO;
using System.Runtime.InteropServices;

namespace Master.Services.Hardware;

internal static class GpuTelemetryReader
{
    private const int MaxNvidiaGpus = 64;
    private const int AdlSensorCount = 256;
    private const int AdlFanRpmSensor = 14;
    private const int AdlEdgeTemperature = 8;
    private const int NvidiaThermalSensorCount = 3;
    private const int AdlRpm = 2;
    private static readonly AdlAllocate Allocate = Marshal.AllocCoTaskMem;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate nint AdlAllocate(int size);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint NvidiaQuery(uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvidiaSession();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvidiaEnumerate([Out, MarshalAs(UnmanagedType.LPArray, SizeConst = MaxNvidiaGpus)] nint[] handles, out uint count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvidiaReadUnsigned(nint gpu, out uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvmlCount(out uint count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvmlDevice(uint index, out nint device);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvmlName(nint device, [Out] byte[] name, uint length);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NvidiaReadTemperature(nint gpu, int index, ref NvidiaThermals settings);

    [StructLayout(LayoutKind.Sequential)]
    private struct NvidiaThermalSensor { public int Controller, Minimum, Maximum, Celsius, Target; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NvidiaThermals
    {
        public uint Version, Count;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaThermalSensorCount)] public NvidiaThermalSensor[] Sensors;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct AdlAdapter
    {
        public int Size, Index;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Udid;
        public int Bus, Device, Function, Vendor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Display;
        public int Present, Exists;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string DriverPath;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string DriverPathExt;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string PlugAndPlayId;
        public int DisplayIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdlPmLog
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = AdlSensorCount * 2)]
        public int[] SupportAndValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdlFanSpeed { public int Size, SpeedType, Speed, Flags; }

    private const string Adl64 = "atiadlxx.dll";
    private const string Adl32 = "atiadlxy.dll";
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AdlCreate(AdlAllocate allocate, int enumerateConnected, out nint context);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AdlDestroy(nint context);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AdlAdapterCount(nint context, out int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AdlAdapterInfo(nint context, nint adapters, int size);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AdlReadLog(nint context, int adapter, ref AdlPmLog data);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AdlReadFanSpeed(nint context, int adapter, int controller, ref AdlFanSpeed data);

    internal readonly record struct Reading(string Name, float? Rpm, float? Celsius);

    internal static List<Reading> Read()
    {
        var readings = new List<Reading>();
        ReadAmd(readings);
        ReadNvidia(readings);
        return readings;
    }

    internal static Dictionary<string, double> ReadNvidiaPowerLimits()
    {
        var limits = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var dll = Load("nvml.dll");
        if (dll == 0) return limits;
        try
        {
            var init = Export<NvidiaSession>(dll, "nvmlInit_v2");
            var shutdown = Export<NvidiaSession>(dll, "nvmlShutdown");
            var count = Export<NvmlCount>(dll, "nvmlDeviceGetCount_v2");
            var device = Export<NvmlDevice>(dll, "nvmlDeviceGetHandleByIndex_v2");
            var name = Export<NvmlName>(dll, "nvmlDeviceGetName");
            var limit = Export<NvidiaReadUnsigned>(dll, "nvmlDeviceGetEnforcedPowerLimit");
            if (init == null || shutdown == null || count == null || device == null || name == null || limit == null || init() != 0)
                return limits;
            try
            {
                if (count(out uint devices) != 0) return limits;
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (uint i = 0; i < Math.Min(devices, MaxNvidiaGpus); i++)
                {
                    var buffer = new byte[96];
                    if (device(i, out var gpu) != 0 || name(gpu, buffer, (uint)buffer.Length) != 0) continue;
                    string key = System.Text.Encoding.ASCII.GetString(buffer).TrimEnd('\0').Trim();
                    if (!names.Add(key)) { limits.Remove(key); continue; }
                    if (limit(gpu, out uint milliwatts) == 0 && milliwatts > 0) limits[key] = milliwatts / 1000.0;
                }
            }
            finally { shutdown(); }
        }
        finally { NativeLibrary.Free(dll); }
        return limits;
    }

    private static void ReadAmd(List<Reading> readings)
    {
        var dll = Load(Environment.Is64BitProcess ? Adl64 : Adl32);
        if (dll == 0) return;
        try
        {
            var create = Export<AdlCreate>(dll, "ADL2_Main_Control_Create");
            var destroy = Export<AdlDestroy>(dll, "ADL2_Main_Control_Destroy");
            var countAdapters = Export<AdlAdapterCount>(dll, "ADL2_Adapter_NumberOfAdapters_Get");
            var info = Export<AdlAdapterInfo>(dll, "ADL2_Adapter_AdapterInfo_Get");
            var readLog = Export<AdlReadLog>(dll, "ADL2_New_QueryPMLogData_Get");
            var readSpeed = Export<AdlReadFanSpeed>(dll, "ADL2_Overdrive5_FanSpeed_Get");
            if (create == null || destroy == null || countAdapters == null || info == null || (readLog == null && readSpeed == null)) return;
            if (create(Allocate, 1, out nint context) != 0 || context == 0) return;
            try
            {
                if (countAdapters(context, out int count) != 0 || count is < 1 or > 256) return;
                int size = Marshal.SizeOf<AdlAdapter>();
                nint buffer = Marshal.AllocHGlobal(size * count);
                try
                {
                    Marshal.Copy(new byte[size * count], 0, buffer, size * count);
                    for (int i = 0; i < count; i++) Marshal.WriteInt32(buffer, i * size, size);
                    if (info(context, buffer, size * count) != 0) return;
                    var sampled = new HashSet<(int Bus, int Device, int Function)>();
                    for (int i = 0; i < count; i++)
                    {
                        var adapter = Marshal.PtrToStructure<AdlAdapter>(buffer + i * size);
                        if (adapter.Vendor is not (1002 or 0x1002) || adapter.Bus < 0) continue;
                        var pci = (adapter.Bus, adapter.Device, adapter.Function);
                        if (sampled.Contains(pci)) continue;
                        var log = new AdlPmLog { Size = Marshal.SizeOf<AdlPmLog>(), SupportAndValue = new int[AdlSensorCount * 2] };
                        int rpm = -1;
                        float? celsius = null;
                        if (readLog?.Invoke(context, adapter.Index, ref log) == 0)
                        {
                            int fan = AdlFanRpmSensor * 2;
                            if (log.SupportAndValue[fan] != 0) rpm = log.SupportAndValue[fan + 1];
                            int temperature = AdlEdgeTemperature * 2;
                            if (log.SupportAndValue[temperature] != 0 &&
                                log.SupportAndValue[temperature + 1] is > 0 and <= 150)
                                celsius = log.SupportAndValue[temperature + 1];
                        }
                        if ((rpm is < 0 or > 50_000) && readSpeed != null)
                        {
                            var speed = new AdlFanSpeed { Size = Marshal.SizeOf<AdlFanSpeed>(), SpeedType = AdlRpm };
                            if (readSpeed(context, adapter.Index, 0, ref speed) == 0 && speed.SpeedType == AdlRpm)
                                rpm = speed.Speed;
                        }
                        float? measuredRpm = rpm is >= 0 and <= 50_000 ? rpm : null;
                        if (measuredRpm == null && celsius == null) continue;
                        sampled.Add(pci);
                        readings.Add(new Reading("AMD", measuredRpm, celsius));
                    }
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            finally { destroy(context); }
        }
        finally { NativeLibrary.Free(dll); }
    }

    private static void ReadNvidia(List<Reading> readings)
    {
        var dll = Load(Environment.Is64BitProcess ? "nvapi64.dll" : "nvapi.dll");
        if (dll == 0) return;
        try
        {
            var query = Export<NvidiaQuery>(dll, "nvapi_QueryInterface");
            if (query == null) return;
            // NVAPI interface IDs are published in NVIDIA's nvapi_interface.h.
            var initialize = Get<NvidiaSession>(query(0x0150e828));
            var unload = Get<NvidiaSession>(query(0xd22bdd7e));
            var enumerate = Get<NvidiaEnumerate>(query(0xe5ac921f));
            var read = Get<NvidiaReadUnsigned>(query(0x5f608315));
            var readTemperature = Get<NvidiaReadTemperature>(query(0xe3640a56));
            if (initialize == null || unload == null || enumerate == null ||
                (read == null && readTemperature == null) || initialize() != 0) return;
            try
            {
                var handles = new nint[MaxNvidiaGpus];
                if (enumerate(handles, out uint count) != 0) return;
                for (int i = 0; i < Math.Min(count, MaxNvidiaGpus); i++)
                {
                    float? rpm = read?.Invoke(handles[i], out uint measured) == 0 && measured <= 50_000 ? measured : null;
                    float? celsius = null;
                    var settings = new NvidiaThermals
                    {
                        Version = (2u << 16) | (uint)Marshal.SizeOf<NvidiaThermals>(),
                        Sensors = new NvidiaThermalSensor[NvidiaThermalSensorCount]
                    };
                    if (readTemperature?.Invoke(handles[i], 15, ref settings) == 0)
                    {
                        for (int j = 0; j < Math.Min(settings.Count, NvidiaThermalSensorCount); j++)
                            if (settings.Sensors[j].Target == 1 && settings.Sensors[j].Celsius is > 0 and <= 150)
                            {
                                celsius = settings.Sensors[j].Celsius;
                                break;
                            }
                    }
                    if (rpm != null || celsius != null) readings.Add(new Reading("NVIDIA", rpm, celsius));
                }
            }
            finally { unload(); }
        }
        finally { NativeLibrary.Free(dll); }
    }

    private static nint Load(string name) =>
        NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, name), out var library) ? library : 0;

    private static T? Export<T>(nint dll, string name) where T : Delegate =>
        NativeLibrary.TryGetExport(dll, name, out nint address) ? Get<T>(address) : null;

    private static T? Get<T>(nint address) where T : Delegate =>
        address == 0 ? null : Marshal.GetDelegateForFunctionPointer<T>(address);
}
