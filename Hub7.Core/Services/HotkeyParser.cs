using System;
using System.Collections.Generic;

namespace Hub7.Core.Services
{
    public sealed class HotkeyParser
    {
        public const int ModAlt = 0x0001;
        public const int ModControl = 0x0002;
        public const int ModShift = 0x0004;
        public const int ModWin = 0x0008;

        public bool TryParse(string gesture, out uint modifiers, out uint virtualKey)
        {
            modifiers = 0;
            virtualKey = 0;
            if (string.IsNullOrWhiteSpace(gesture))
            {
                return false;
            }

            string[] parts = gesture.Split('+');
            if (parts.Length == 0)
            {
                return false;
            }

            foreach (string rawPart in parts)
            {
                string part = rawPart.Trim();
                if (string.Equals(part, "Ctrl", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(part, "Control", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= ModControl;
                }
                else if (string.Equals(part, "Alt", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= ModAlt;
                }
                else if (string.Equals(part, "Shift", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= ModShift;
                }
                else if (string.Equals(part, "Win", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(part, "Windows", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= ModWin;
                }
                else
                {
                    if (part.Length == 1)
                    {
                        char value = char.ToUpperInvariant(part[0]);
                        if (value >= 'A' && value <= 'Z')
                        {
                            virtualKey = value;
                            continue;
                        }
                        if (value >= '0' && value <= '9')
                        {
                            virtualKey = value;
                            continue;
                        }
                    }
                    if (part.Length > 1 && (part[0] == 'F' || part[0] == 'f'))
                    {
                        int functionKey;
                        if (int.TryParse(part.Substring(1), out functionKey) &&
                            functionKey >= 1 && functionKey <= 24)
                        {
                            virtualKey = (uint)(0x70 + functionKey - 1);
                            continue;
                        }
                    }
                    if (string.Equals(part, "Space", StringComparison.OrdinalIgnoreCase))
                    {
                        virtualKey = 0x20;
                        continue;
                    }
                    return false;
                }
            }

            return virtualKey != 0;
        }
    }

    public sealed class AutostartService
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public bool IsEnabled
        {
            get
            {
                try
                {
                    using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))
                    {
                        return key != null && key.GetValue("Hub7") != null;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        public void SetEnabled(bool enabled)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey key =
                    Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (enabled)
                    {
                        string path = System.Reflection.Assembly.GetEntryAssembly().Location;
                        key.SetValue("Hub7", "\"" + path + "\"");
                    }
                    else
                    {
                        key.DeleteValue("Hub7", false);
                    }
                }
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.WriteLine(exception.ToString());
            }
        }
    }

    public sealed class FileLogger
    {
        private readonly object sync = new object();

        public FileLogger()
        {
            Rotate();
        }

        public void Info(string message)
        {
            Write("INFO", message);
        }

        public void Warn(string message)
        {
            Write("WARN", message);
        }

        public void Error(string message)
        {
            Write("ERROR", message);
        }

        private void Write(string level, string message)
        {
            try
            {
                string directory = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Hub7",
                    "logs");
                System.IO.Directory.CreateDirectory(directory);
                string file = System.IO.Path.Combine(directory,
                    "hub7-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] [" +
                              level + "] " + (message ?? string.Empty);
                lock (sync)
                {
                    System.IO.File.AppendAllText(file, line + Environment.NewLine);
                }
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.WriteLine(exception.ToString());
            }
        }

        private void Rotate()
        {
            try
            {
                string directory = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Hub7", "logs");
                if (!System.IO.Directory.Exists(directory))
                {
                    return;
                }
                DateTime limit = DateTime.Now.AddDays(-7);
                foreach (string file in System.IO.Directory.GetFiles(directory, "hub7-*.log"))
                {
                    System.IO.FileInfo info = new System.IO.FileInfo(file);
                    if (info.LastWriteTime < limit)
                    {
                        System.IO.File.Delete(file);
                    }
                }
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.WriteLine(exception.ToString());
            }
        }
    }
}
