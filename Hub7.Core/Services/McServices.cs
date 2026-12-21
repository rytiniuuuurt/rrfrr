using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace Hub7.Core.Services
{
    public sealed class McBackupService
    {
        private readonly string backupDirectory;

        public McBackupService()
        {
            backupDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "mc-backups");
            Directory.CreateDirectory(backupDirectory);
        }

        public string Create(string profileId, string minecraftDirectory)
        {
            string savesDirectory = Path.Combine(minecraftDirectory, "saves");
            if (!Directory.Exists(savesDirectory))
            {
                throw new DirectoryNotFoundException("Папка saves Minecraft не найдена.");
            }
            string file = Path.Combine(backupDirectory,
                profileId + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip");
            if (File.Exists(file))
            {
                file = Path.Combine(backupDirectory,
                    profileId + "-" + Guid.NewGuid().ToString("N") + ".zip");
            }
            ZipFile.CreateFromDirectory(savesDirectory, file);
            RemoveOld(profileId);
            return file;
        }

        public IReadOnlyList<string> List(string profileId)
        {
            string prefix = (profileId ?? string.Empty) + "-";
            return Directory.GetFiles(backupDirectory, prefix + "*.zip")
                .OrderByDescending(path => path)
                .ToArray();
        }

        public void Restore(string archivePath, string minecraftDirectory)
        {
            if (!File.Exists(archivePath))
            {
                throw new FileNotFoundException("Архив бэкапа не найден.", archivePath);
            }
            string savesDirectory = Path.Combine(minecraftDirectory, "saves");
            Directory.CreateDirectory(savesDirectory);
            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        continue;
                    }
                    string destination = Path.Combine(savesDirectory,
                        entry.FullName.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    entry.ExtractToFile(destination, true);
                }
            }
        }

        private void RemoveOld(string profileId)
        {
            IReadOnlyList<string> files = List(profileId);
            for (int i = 10; i < files.Count; i++)
            {
                File.Delete(files[i]);
            }
        }
    }

    public sealed class CrashReport
    {
        public string Summary { get; set; }
        public string Cause { get; set; }
        public string Suggestions { get; set; }
    }

    public sealed class McCrashParser
    {
        public CrashReport Parse(string minecraftDirectory)
        {
            CrashReport report = new CrashReport
            {
                Summary = "Краш-сводка не найдена.",
                Cause = "Причина не определена.",
                Suggestions = "Проверьте логи и список модов."
            };
            string logPath = Path.Combine(minecraftDirectory, "logs", "latest.log");
            string text = File.Exists(logPath) ? File.ReadAllText(logPath) : string.Empty;
            string crashDirectory = Path.Combine(minecraftDirectory, "crash-reports");
            if (Directory.Exists(crashDirectory))
            {
                string latest = Directory.GetFiles(crashDirectory, "*.txt")
                    .OrderByDescending(path => path)
                    .FirstOrDefault();
                if (latest != null)
                {
                    text += Environment.NewLine + File.ReadAllText(latest);
                }
            }

            Match match = Regex.Match(text,
                @"(OutOfMemoryError|Missing mod|Mod loading failed|Caused by:|Exception)",
                RegexOptions.IgnoreCase);
            if (match.Success)
            {
                report.Cause = match.Value;
                report.Summary = text.Split(new[] { '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? report.Summary;
                if (match.Value.IndexOf("OutOfMemory", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    report.Suggestions = "Увеличьте память или проверьте настройки Java.";
                }
                else if (match.Value.IndexOf("mod", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    report.Suggestions = "Проверьте версии и зависимости модов.";
                }
            }
            return report;
        }
    }
}
