using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Master.Services
{
    public static class NetworkInfoService
    {
        private static DateTime _lastCacheTime = DateTime.MinValue;
        private static CachedNetworkInfo _cache = new();
        private static readonly object _syncLock = new();

        private class CachedNetworkInfo
        {
            public string LocalIPv4 = "127.0.0.1";
            public string LocalIPv6 = "Desativado";
            public string Localhost = "127.0.0.1";
            public string Gateway = "192.168.1.1";
            public string Dns = "1.1.1.1";
            public string AdapterName = "Interface Primária";
            public string ConnectionType = "Ethernet / Wi-Fi";
            public string VpnStatus = "Desconectada";
            public string ProxyStatus = "Nenhum (Direto)";
            public string MacAddress = "00:00:00:00:00:00";
            public string Hostname = Environment.MachineName;
            public string Status = "Conectado";
        }

        private static void EnsureCached()
        {
            lock (_syncLock)
            {
                if ((DateTime.Now - _lastCacheTime).TotalSeconds < 3 && _cache != null)
                    return;

                var info = new CachedNetworkInfo
                {
                    Localhost = "127.0.0.1",
                    Hostname = Environment.MachineName
                };

                try
                {
                    var interfaces = NetworkInterface.GetAllNetworkInterfaces();
                    var activeNic = interfaces.FirstOrDefault(nic =>
                        nic.OperationalStatus == OperationalStatus.Up &&
                        nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        !nic.Description.ToLowerInvariant().Contains("virtual") &&
                        !nic.Description.ToLowerInvariant().Contains("pseudo"));

                    if (activeNic == null)
                    {
                        activeNic = interfaces.FirstOrDefault(nic =>
                            nic.OperationalStatus == OperationalStatus.Up &&
                            nic.NetworkInterfaceType != NetworkInterfaceType.Loopback);
                    }

                    if (activeNic != null)
                    {
                        info.AdapterName = activeNic.Name;
                        info.Status = activeNic.OperationalStatus == OperationalStatus.Up ? "Conectado à Internet" : "Desconectado";

                        // Tipo de conexão
                        if (activeNic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                            info.ConnectionType = "Wi-Fi (Sem Fio)";
                        else if (activeNic.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                            info.ConnectionType = "Ethernet (Cabo)";
                        else
                            info.ConnectionType = activeNic.NetworkInterfaceType.ToString();

                        // MAC
                        var phys = activeNic.GetPhysicalAddress().GetAddressBytes();
                        if (phys != null && phys.Length > 0)
                            info.MacAddress = string.Join(":", phys.Select(b => b.ToString("X2")));

                        var ipProps = activeNic.GetIPProperties();

                        // IPv4
                        var ipv4 = ipProps.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);
                        if (ipv4 != null)
                            info.LocalIPv4 = ipv4.Address.ToString();

                        // IPv6
                        var ipv6 = ipProps.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6 && !a.Address.IsIPv6LinkLocal);
                        if (ipv6 != null)
                            info.LocalIPv6 = ipv6.Address.ToString();
                        else
                        {
                            var linkLocal = ipProps.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6);
                            info.LocalIPv6 = linkLocal != null ? linkLocal.Address.ToString() : "N/A (Desativado)";
                        }

                        // Gateway
                        var gw = ipProps.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork);
                        if (gw != null)
                            info.Gateway = gw.Address.ToString();

                        // DNS
                        var dnsList = ipProps.DnsAddresses.Where(d => d.AddressFamily == AddressFamily.InterNetwork).Take(2).ToList();
                        if (dnsList.Count > 0)
                            info.Dns = string.Join(" / ", dnsList.Select(d => d.ToString()));
                    }

                    // Detecção de VPN
                    bool vpnFound = false;
                    string vpnName = "";
                    foreach (var nic in interfaces)
                    {
                        if (nic.OperationalStatus == OperationalStatus.Up)
                        {
                            string desc = nic.Description.ToLowerInvariant();
                            string name = nic.Name.ToLowerInvariant();
                            if (desc.Contains("wireguard") || name.Contains("wireguard")) { vpnFound = true; vpnName = "WireGuard"; break; }
                            if (desc.Contains("openvpn") || name.Contains("openvpn") || desc.Contains("tap-") || desc.Contains("tun")) { vpnFound = true; vpnName = "OpenVPN"; break; }
                            if (desc.Contains("tailscale") || name.Contains("tailscale")) { vpnFound = true; vpnName = "Tailscale"; break; }
                            if (desc.Contains("zerotier") || name.Contains("zerotier")) { vpnFound = true; vpnName = "ZeroTier"; break; }
                            if (desc.Contains("nordvpn") || desc.Contains("proton") || desc.Contains("expressvpn") || desc.Contains("anyconnect") || desc.Contains("fortinet")) { vpnFound = true; vpnName = "VPN Ativa"; break; }
                        }
                    }
                    info.VpnStatus = vpnFound ? $"Ativa ({vpnName})" : "Nenhuma / Desconectada";

                    // Detecção de Proxy
                    try
                    {
                        var proxy = WebRequest.GetSystemWebProxy();
                        var testUri = new Uri("http://www.google.com");
                        var proxyUri = proxy.GetProxy(testUri);
                        if (proxyUri != null && proxyUri != testUri)
                        {
                            info.ProxyStatus = $"Ativo ({proxyUri.Host}:{proxyUri.Port})";
                        }
                        else
                        {
                            info.ProxyStatus = "Nenhum (Conexão Direta)";
                        }
                    }
                    catch
                    {
                        info.ProxyStatus = "Nenhum (Conexão Direta)";
                    }
                }
                catch
                {
                    // Fallback silencioso
                }

                _cache = info;
                _lastCacheTime = DateTime.Now;
            }
        }

        public static string GetLocalIPv4() { EnsureCached(); return _cache.LocalIPv4; }
        public static string GetLocalIPv6() { EnsureCached(); return _cache.LocalIPv6; }
        public static string GetLocalhost() { return "127.0.0.1"; }
        public static string GetGateway() { EnsureCached(); return _cache.Gateway; }
        public static string GetDns() { EnsureCached(); return _cache.Dns; }
        public static string GetActiveAdapterName() { EnsureCached(); return _cache.AdapterName; }
        public static string GetConnectionType() { EnsureCached(); return _cache.ConnectionType; }
        public static string GetVpnStatus() { EnsureCached(); return _cache.VpnStatus; }
        public static string GetProxyStatus() { EnsureCached(); return _cache.ProxyStatus; }
        public static string GetMacAddress() { EnsureCached(); return _cache.MacAddress; }
        public static string GetHostname() { EnsureCached(); return _cache.Hostname; }
        public static string GetNetworkStatus() { EnsureCached(); return _cache.Status; }
    }
}
