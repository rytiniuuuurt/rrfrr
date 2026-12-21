using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Hub7.Core.Services
{
    public sealed class MusicTrack
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string FilePath { get; set; }
        public DateTime AddedAt { get; set; }
    }

    public sealed class MusicLibraryService
    {
        private readonly string musicDirectory;

        public MusicLibraryService()
        {
            musicDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "music");
            Directory.CreateDirectory(musicDirectory);
        }

        public string MusicDirectory { get { return musicDirectory; } }

        public IReadOnlyList<string> Scan()
        {
            return Directory.GetFiles(musicDirectory)
                .Where(IsSupported)
                .ToArray();
        }

        public string Import(string sourcePath)
        {
            if (!File.Exists(sourcePath) || !IsSupported(sourcePath))
            {
                return null;
            }
            string destination = Path.Combine(musicDirectory, Path.GetFileName(sourcePath));
            int suffix = 1;
            while (File.Exists(destination))
            {
                if (string.Equals(Path.GetFullPath(sourcePath),
                    Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                {
                    return destination;
                }
                destination = Path.Combine(musicDirectory,
                    Path.GetFileNameWithoutExtension(sourcePath) + " (" + suffix + ")" +
                    Path.GetExtension(sourcePath));
                suffix++;
            }
            File.Copy(sourcePath, destination);
            return destination;
        }

        public static bool IsSupported(string path)
        {
            string extension = Path.GetExtension(path ?? string.Empty);
            return extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".wav", StringComparison.OrdinalIgnoreCase) ||
                   extension.Equals(".m4a", StringComparison.OrdinalIgnoreCase);
        }
    }
}
