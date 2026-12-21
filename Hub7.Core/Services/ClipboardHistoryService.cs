using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;

namespace Hub7.Core.Services
{
    public sealed class ClipboardEntry
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsPinned { get; set; }
    }

    public sealed class ClipboardHistoryService
    {
        private readonly object sync = new object();
        private readonly string filePath;

        public ClipboardHistoryService()
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7");
            Directory.CreateDirectory(directory);
            filePath = Path.Combine(directory, "clipboard.json");
        }

        public List<ClipboardEntry> GetHistory()
        {
            lock (sync)
            {
                if (!File.Exists(filePath))
                {
                    return new List<ClipboardEntry>();
                }
                try
                {
                    DataContractJsonSerializer serializer =
                        new DataContractJsonSerializer(typeof(List<ClipboardEntry>));
                    using (FileStream stream = File.OpenRead(filePath))
                    {
                        return (List<ClipboardEntry>)serializer.ReadObject(stream);
                    }
                }
                catch
                {
                    return new List<ClipboardEntry>();
                }
            }
        }

        public void Add(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            lock (sync)
            {
                List<ClipboardEntry> history = GetHistoryLocked();
                ClipboardEntry existing = history.Find(entry =>
                    string.Equals(entry.Text, text, StringComparison.Ordinal));
                if (existing != null)
                {
                    existing.Timestamp = DateTime.Now;
                }
                else
                {
                    history.Insert(0, new ClipboardEntry
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Text = text,
                        Timestamp = DateTime.Now
                    });
                }
                while (history.Count > 100)
                {
                    history.RemoveAt(history.Count - 1);
                }
                SaveLocked(history);
            }
        }

        private List<ClipboardEntry> GetHistoryLocked()
        {
            if (!File.Exists(filePath))
            {
                return new List<ClipboardEntry>();
            }
            try
            {
                DataContractJsonSerializer serializer =
                    new DataContractJsonSerializer(typeof(List<ClipboardEntry>));
                using (FileStream stream = File.OpenRead(filePath))
                {
                    return (List<ClipboardEntry>)serializer.ReadObject(stream) ??
                           new List<ClipboardEntry>();
                }
            }
            catch
            {
                return new List<ClipboardEntry>();
            }
        }

        private void SaveLocked(List<ClipboardEntry> history)
        {
            DataContractJsonSerializer serializer =
                new DataContractJsonSerializer(typeof(List<ClipboardEntry>));
            using (FileStream stream = File.Create(filePath))
            {
                serializer.WriteObject(stream, history);
            }
        }
    }
}
