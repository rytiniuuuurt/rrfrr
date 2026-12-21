using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Hub7.Integrations.Vpn
{
    public enum VpnStatus
    {
        Disconnected,
        Connecting,
        Connected,
        Error
    }

    public sealed class WireGuardVpnProvider
    {
        public VpnStatus Status { get; private set; }

        public async Task<VpnStatus> ConnectAsync(string configPath)
        {
            if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
            {
                Status = VpnStatus.Error;
                return Status;
            }

            Status = VpnStatus.Connecting;
            string wireGuardPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "WireGuard", "wireguard.exe");
            if (!File.Exists(wireGuardPath))
            {
                Status = VpnStatus.Error;
                return Status;
            }

            return await Task.Run(delegate
            {
                ProcessStartInfo startInfo = new ProcessStartInfo(wireGuardPath,
                    "/installtunnelservice \"" + configPath + "\"")
                {
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    Verb = "runas"
                };
                try
                {
                    using (Process process = Process.Start(startInfo))
                    {
                        if (process != null)
                        {
                            process.WaitForExit(15000);
                        }
                    }
                    Status = VpnStatus.Connected;
                }
                catch
                {
                    Status = VpnStatus.Error;
                }
                return Status;
            });
        }

        public async Task<VpnStatus> DisconnectAsync(string tunnelName)
        {
            if (string.IsNullOrWhiteSpace(tunnelName))
            {
                Status = VpnStatus.Disconnected;
                return Status;
            }
            return await Task.Run(delegate
            {
                ProcessStartInfo startInfo = new ProcessStartInfo("sc.exe",
                    "stop \"WireGuardTunnel$" + tunnelName + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                try
                {
                    using (Process process = Process.Start(startInfo))
                    {
                        if (process != null)
                        {
                            process.WaitForExit(15000);
                        }
                    }
                    Status = VpnStatus.Disconnected;
                }
                catch
                {
                    Status = VpnStatus.Error;
                }
                return Status;
            });
        }
    }
}
