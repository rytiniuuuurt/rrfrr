using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hub7.Core.Models;

namespace Hub7.Core.Services
{
    public sealed class VpnConfigStore
    {
        private readonly string vpnDirectory;

        public VpnConfigStore()
        {
            vpnDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "vpn");
            Directory.CreateDirectory(vpnDirectory);
        }

        public string ImportFromText(string name, string confText)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Название конфигурации не задано.");
            }
            if (string.IsNullOrWhiteSpace(confText))
            {
                throw new ArgumentException("Текст конфигурации пуст.");
            }

            Dictionary<string, string> interfaceValues = ParseSection(confText, "[Interface]");
            Dictionary<string, string> peerValues = ParseSection(confText, "[Peer]");
            if (!interfaceValues.ContainsKey("PrivateKey") ||
                !interfaceValues.ContainsKey("Address") ||
                !peerValues.ContainsKey("PublicKey") ||
                !peerValues.ContainsKey("Endpoint"))
            {
                throw new ArgumentException("Конфигурация должна содержать PrivateKey, Address, PublicKey и Endpoint.");
            }

            VpnConfig config = new VpnConfig
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                Type = VpnType.WireGuard,
                InterfaceAddress = interfaceValues["Address"],
                Dns = interfaceValues.ContainsKey("DNS") ? interfaceValues["DNS"] : null,
                Endpoint = peerValues["Endpoint"],
                AllowedIPs = peerValues.ContainsKey("AllowedIPs") ? peerValues["AllowedIPs"] : null,
                PublicKey = peerValues["PublicKey"]
            };
            config.Path = Path.Combine(vpnDirectory, config.Id + ".conf");
            File.WriteAllText(config.Path, confText);
            return config.Id;
        }

        public void Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return;
            }
            string path = Path.Combine(vpnDirectory, id + ".conf");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static Dictionary<string, string> ParseSection(string text, string section)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            bool inSection = false;
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("[", StringComparison.Ordinal) &&
                    line.EndsWith("]", StringComparison.Ordinal))
                {
                    inSection = string.Equals(line, section, StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inSection || string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                {
                    continue;
                }
                int separator = line.IndexOf('=');
                if (separator > 0)
                {
                    values[line.Substring(0, separator).Trim()] =
                        line.Substring(separator + 1).Trim();
                }
            }
            return values;
        }
    }
}
