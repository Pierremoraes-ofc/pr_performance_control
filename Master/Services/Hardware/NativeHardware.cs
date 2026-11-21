using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;

namespace Master.Services.Hardware
{
    internal sealed record CacheInfo(byte Level, byte Associativity, ushort LineSize, uint Size, uint Type, int Count);
    internal sealed record GraphicsAdapter(string Name, string Luid, uint VendorId, uint DeviceId, uint SubsystemId, uint Revision, ulong DedicatedVideo, ulong DedicatedSystem, ulong SharedSystem);
    internal sealed record CpuIdentity(string Vendor, string Brand, string Signature, int Family, int Model, int Stepping, string Instructions, bool Hypervisor);
    internal sealed record MemoryState(ulong Total, ulong Available, uint Load);

    internal static class NativeHardware
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            public uint Length, Load;
            public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct AdapterDescription
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
            public uint VendorId, DeviceId, SubSystemId, Revision;
            public nuint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
            public uint LuidLow;
            public int LuidHigh;
            public uint Flags;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumAdapters(IntPtr self, uint index, out IntPtr adapter);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDescription(IntPtr self, out AdapterDescription description);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLogicalProcessorInformationEx(int relationship, IntPtr buffer, ref uint length);

        [DllImport("dxgi.dll", ExactSpelling = true)]
        private static extern int CreateDXGIFactory1(ref Guid id, out IntPtr factory);

        public static MemoryState ReadMemory()
        {
            try
            {
                var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
                if (GlobalMemoryStatusEx(ref status))
                {
                    return new MemoryState(status.TotalPhysical, status.AvailablePhysical, status.Load);
                }
            }
            catch { }
            return new MemoryState(0, 0, 0);
        }

        public static IReadOnlyList<CacheInfo> ReadCaches()
        {
            try
            {
                uint size = 0;
                GetLogicalProcessorInformationEx(2, IntPtr.Zero, ref size);
                if (size == 0 || size > 16 * 1024 * 1024) return Array.Empty<CacheInfo>();

                var buffer = Marshal.AllocHGlobal((int)size);
                try
                {
                    if (!GetLogicalProcessorInformationEx(2, buffer, ref size)) return Array.Empty<CacheInfo>();
                    var caches = new List<CacheInfo>();
                    for (var offset = 0; offset + 20 <= size;)
                    {
                        var p = IntPtr.Add(buffer, offset);
                        var recordSize = Marshal.ReadInt32(p, 4);
                        if (recordSize < 20 || (long)offset + recordSize > size) break;
                        if (Marshal.ReadInt32(p) == 2)
                        {
                            caches.Add(new CacheInfo(
                                Marshal.ReadByte(p, 8),
                                Marshal.ReadByte(p, 9),
                                (ushort)Marshal.ReadInt16(p, 10),
                                (uint)Marshal.ReadInt32(p, 12),
                                (uint)Marshal.ReadInt32(p, 16),
                                1
                            ));
                        }
                        offset += recordSize;
                    }
                    return caches.GroupBy(c => (c.Level, c.Associativity, c.LineSize, c.Size, c.Type))
                        .Select(g => g.First() with { Count = g.Count() })
                        .OrderBy(c => c.Level).ThenBy(c => c.Type)
                        .ToArray();
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            catch
            {
                return Array.Empty<CacheInfo>();
            }
        }

        public static IReadOnlyList<GraphicsAdapter> ReadGraphics()
        {
            try
            {
                var id = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
                if (CreateDXGIFactory1(ref id, out var factory) < 0) return Array.Empty<GraphicsAdapter>();

                try
                {
                    var enumerate = VTable<EnumAdapters>(factory, 12);
                    var adapters = new List<GraphicsAdapter>();
                    for (uint i = 0; i < 64; i++)
                    {
                        var hr = enumerate(factory, i, out var adapter);
                        if ((uint)hr == 0x887A0002) break; // DXGI_ERROR_NOT_FOUND
                        if (hr < 0) break;

                        try
                        {
                            var getDesc = VTable<GetDescription>(adapter, 10);
                            if (getDesc(adapter, out var description) >= 0)
                            {
                                if ((description.Flags & 2) == 0) // ignora Microsoft basic render adapter
                                {
                                    adapters.Add(new GraphicsAdapter(
                                        description.Description.TrimEnd('\0'),
                                        $"{(uint)description.LuidHigh:X8}:{description.LuidLow:X8}",
                                        description.VendorId,
                                        description.DeviceId,
                                        description.SubSystemId,
                                        description.Revision,
                                        (ulong)description.DedicatedVideoMemory,
                                        (ulong)description.DedicatedSystemMemory,
                                        (ulong)description.SharedSystemMemory
                                    ));
                                }
                            }
                        }
                        finally
                        {
                            Marshal.Release(adapter);
                        }
                    }
                    return adapters.DistinctBy(a => a.Luid).ToArray();
                }
                finally
                {
                    Marshal.Release(factory);
                }
            }
            catch
            {
                return Array.Empty<GraphicsAdapter>();
            }
        }

        private static T VTable<T>(IntPtr instance, int slot) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size));

        public static CpuIdentity? ReadCpuIdentity()
        {
            try
            {
                if (!X86Base.IsSupported) return null;
                var leaf0 = X86Base.CpuId(0, 0);
                var vendorBytes = new byte[12];
                BitConverter.GetBytes(leaf0.Ebx).CopyTo(vendorBytes, 0);
                BitConverter.GetBytes(leaf0.Edx).CopyTo(vendorBytes, 4);
                BitConverter.GetBytes(leaf0.Ecx).CopyTo(vendorBytes, 8);
                if (leaf0.Eax < 1) return null;

                var leaf1 = X86Base.CpuId(1, 0);
                uint signature = (uint)leaf1.Eax;
                int baseFamily = (int)((signature >> 8) & 15), model = (int)((signature >> 4) & 15);
                int family = baseFamily == 15 ? baseFamily + (int)((signature >> 20) & 255) : baseFamily;
                if (baseFamily is 6 or 15) model |= (int)((signature >> 16) & 15) << 4;

                var features = new List<string>();
                void Add(int bits, int bit, string name)
                {
                    if (((uint)bits & (1u << bit)) != 0) features.Add(name);
                }

                Add(leaf1.Edx, 23, "MMX");
                Add(leaf1.Edx, 25, "SSE");
                Add(leaf1.Edx, 26, "SSE2");
                Add(leaf1.Ecx, 0, "SSE3");
                Add(leaf1.Ecx, 9, "SSSE3");
                Add(leaf1.Ecx, 19, "SSE4.1");
                Add(leaf1.Ecx, 20, "SSE4.2");
                Add(leaf1.Ecx, 25, "AES");
                Add(leaf1.Ecx, 28, "AVX");
                Add(leaf1.Ecx, 12, "FMA3");
                Add(leaf1.Ecx, 30, "RDRAND");

                if (leaf0.Eax >= 7)
                {
                    var leaf7 = X86Base.CpuId(7, 0);
                    Add(leaf7.Ebx, 3, "BMI1");
                    Add(leaf7.Ebx, 5, "AVX2");
                    Add(leaf7.Ebx, 8, "BMI2");
                    Add(leaf7.Ebx, 16, "AVX-512F");
                    Add(leaf7.Ebx, 18, "RDSEED");
                    Add(leaf7.Ebx, 29, "SHA");
                }

                string brand = "";
                var maxExtended = (uint)X86Base.CpuId(unchecked((int)0x80000000), 0).Eax;
                if (maxExtended >= 0x80000001)
                {
                    var extended = X86Base.CpuId(unchecked((int)0x80000001), 0);
                    Add(extended.Edx, 20, "NX");
                    Add(extended.Edx, 29, "x86-64");
                    Add(extended.Ecx, 5, "LZCNT");
                }

                if (maxExtended >= 0x80000004)
                {
                    var brandBytes = new byte[48];
                    for (uint i = 0; i < 3; i++)
                    {
                        var bLeaf = X86Base.CpuId(unchecked((int)(0x80000002 + i)), 0);
                        BitConverter.GetBytes(bLeaf.Eax).CopyTo(brandBytes, (int)(i * 16));
                        BitConverter.GetBytes(bLeaf.Ebx).CopyTo(brandBytes, (int)(i * 16 + 4));
                        BitConverter.GetBytes(bLeaf.Ecx).CopyTo(brandBytes, (int)(i * 16 + 8));
                        BitConverter.GetBytes(bLeaf.Edx).CopyTo(brandBytes, (int)(i * 16 + 12));
                    }
                    brand = Encoding.ASCII.GetString(brandBytes).Trim().Trim('\0').Trim();
                }

                return new CpuIdentity(
                    Encoding.ASCII.GetString(vendorBytes),
                    brand,
                    $"0x{signature:X8}",
                    family,
                    model,
                    (int)(signature & 15),
                    string.Join(", ", features),
                    ((uint)leaf1.Ecx & (1u << 31)) != 0
                );
            }
            catch
            {
                return null;
            }
        }
    }
}
