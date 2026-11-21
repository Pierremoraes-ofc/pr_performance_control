using System;
using System.Collections.Generic;

namespace Master.Services.Hardware
{
    public class CpuTabInfo
    {
        public string ProcessorName { get; set; } = "Carregando...";
        public string CodeName { get; set; } = "";
        public string MaxTdp { get; set; } = "";
        public string Package { get; set; } = "";
        public string Technology { get; set; } = "";
        public string CoreVoltage { get; set; } = "1.250 V";
        public string Specification { get; set; } = "";
        public string Family { get; set; } = "";
        public string Model { get; set; } = "";
        public string Stepping { get; set; } = "";
        public string ExtFamily { get; set; } = "";
        public string ExtModel { get; set; } = "";
        public string Revision { get; set; } = "";
        public string Instructions { get; set; } = "";

        // Clocks
        public string CoreSpeed { get; set; } = "";
        public string Multiplier { get; set; } = "";
        public string BusSpeed { get; set; } = "100.00 MHz";
        public string RatedFsb { get; set; } = "N/A";

        // Cache
        public string L1Data { get; set; } = "N/A";
        public string L1Inst { get; set; } = "N/A";
        public string Level2 { get; set; } = "N/A";
        public string Level3 { get; set; } = "N/A";

        // Selection
        public string Socket { get; set; } = "Socket #1";
        public int Cores { get; set; } = 0;
        public int Threads { get; set; } = 0;
    }

    public class MainboardTabInfo
    {
        public string Manufacturer { get; set; } = "";
        public string Model { get; set; } = "";
        public string BusSpecs { get; set; } = "PCI-Express 4.0";
        public string Chipset { get; set; } = "";
        public string Southbridge { get; set; } = "";

        // BIOS
        public string BiosBrand { get; set; } = "";
        public string BiosVersion { get; set; } = "";
        public string BiosDate { get; set; } = "";

        // Graphic Interface
        public string GpuInterfaceBus { get; set; } = "PCI-Express";
        public string CurrentLinkWidth { get; set; } = "x16";
        public string MaxSupportedLinkWidth { get; set; } = "x16";
    }

    public class MemoryTabInfo
    {
        public string Type { get; set; } = "DDR4";
        public string Channel { get; set; } = "Dual";
        public string Size { get; set; } = "";
        public string UncoreFrequency { get; set; } = "";

        public string DramFrequency { get; set; } = "";
        public string FsbDram { get; set; } = "1:1";
        public string ConfiguredSpeed { get; set; } = "";
        public string FormFactor { get; set; } = "DIMM";
        public string SlotsSummary { get; set; } = "";
        public ulong TotalPhysicalBytes { get; set; }
        public ulong AvailablePhysicalBytes { get; set; }
        public uint MemoryLoadPercent { get; set; }
    }

    public class SpdSlotInfo
    {
        public int SlotIndex { get; set; }
        public string SlotName { get; set; } = "";
        public string ModuleSize { get; set; } = "";
        public string MaxBandwidth { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string PartNumber { get; set; } = "";
        public string SerialNumber { get; set; } = "";
        public string BankLocator { get; set; } = "";
        public string Ranks { get; set; } = "";
        public string Voltage { get; set; } = "";
    }

    public class GraphicsCardInfo
    {
        public string Name { get; set; } = "";
        public string BoardManuf { get; set; } = "";
        public string CodeName { get; set; } = "";
        public string Technology { get; set; } = "";
        public string Revision { get; set; } = "";

        public string DriverVersion { get; set; } = "";
        public string DriverDate { get; set; } = "";
        public string Resolution { get; set; } = "";

        public string MemorySize { get; set; } = "";
        public string MemoryType { get; set; } = "";
        public string BusWidth { get; set; } = "";
        public string SharedMemory { get; set; } = "";
    }

    public class SystemAboutInfo
    {
        public string OsCaption { get; set; } = "";
        public string OsVersion { get; set; } = "";
        public string OsBuild { get; set; } = "";
        public string OsArchitecture { get; set; } = "";
        public string InstallDate { get; set; } = "";
        public string ComputerName { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Uptime { get; set; } = "";
    }

    public class SystemInfoSnapshot
    {
        public CpuTabInfo Cpu { get; set; } = new();
        public MainboardTabInfo Mainboard { get; set; } = new();
        public MemoryTabInfo Memory { get; set; } = new();
        public List<SpdSlotInfo> SpdSlots { get; set; } = new();
        public List<GraphicsCardInfo> GraphicsCards { get; set; } = new();
        public SystemAboutInfo System { get; set; } = new();
    }
}
