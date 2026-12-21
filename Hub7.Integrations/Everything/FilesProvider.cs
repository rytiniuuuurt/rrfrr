using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Hub7.Core.Services;

namespace Hub7.Integrations.Everything
{
    public sealed class FilesProvider : ISearchProvider
    {
        [DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
        private static extern void Everything_SetSearchW(string search);

        [DllImport("Everything64.dll")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool Everything_QueryW(bool wait);

        [DllImport("Everything64.dll")]
        private static extern int Everything_GetNumResults();

        [DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
        private static extern uint Everything_GetResultFullPathNameW(int index,
            [Out] StringBuilder buffer, uint bufferLength);

        [DllImport("Everything32.dll", CharSet = CharSet.Unicode)]
        private static extern void Everything32_SetSearchW(string search);

        [DllImport("Everything32.dll")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool Everything32_QueryW(bool wait);

        [DllImport("Everything32.dll")]
        private static extern int Everything32_GetNumResults();

        [DllImport("Everything32.dll", CharSet = CharSet.Unicode)]
        private static extern uint Everything32_GetResultFullPathNameW(int index,
            [Out] StringBuilder buffer, uint bufferLength);

        public string Name { get { return "Файлы"; } }

        public async Task<IReadOnlyList<SearchResultItem>> SearchAsync(
            string query, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new SearchResultItem[0];
            }

            try
            {
                return await Task.Run(delegate
                {
                    return SearchEverything64(query);
                }, cancellationToken);
            }
            catch (DllNotFoundException)
            {
                try
                {
                    return SearchEverything32(query);
                }
                catch (DllNotFoundException)
                {
                    return SearchEs(query);
                }
            }
            catch (Exception)
            {
                return new SearchResultItem[0];
            }
        }

        private static IReadOnlyList<SearchResultItem> SearchEverything64(string query)
        {
            Everything_SetSearchW(query);
            if (!Everything_QueryW(true))
            {
                return new SearchResultItem[0];
            }
            return ReadResults(delegate(int index, StringBuilder buffer)
            {
                return Everything_GetResultFullPathNameW(index, buffer, (uint)buffer.Capacity);
            }, Everything_GetNumResults());
        }

        private static IReadOnlyList<SearchResultItem> SearchEverything32(string query)
        {
            Everything32_SetSearchW(query);
            if (!Everything32_QueryW(true))
            {
                return new SearchResultItem[0];
            }
            return ReadResults(delegate(int index, StringBuilder buffer)
            {
                return Everything32_GetResultFullPathNameW(index, buffer, (uint)buffer.Capacity);
            }, Everything32_GetNumResults());
        }

        private static IReadOnlyList<SearchResultItem> ReadResults(
            Func<int, StringBuilder, uint> getPath, int count)
        {
            List<SearchResultItem> results = new List<SearchResultItem>();
            for (int i = 0; i < Math.Min(count, 50); i++)
            {
                StringBuilder buffer = new StringBuilder(32768);
                getPath(i, buffer);
                string path = buffer.ToString();
                if (!string.IsNullOrEmpty(path))
                {
                    results.Add(new SearchResultItem
                    {
                        Id = path,
                        Title = Path.GetFileName(path),
                        Subtitle = path,
                        Kind = "Файл",
                        ResultKind = SearchResultKind.File,
                        Score = 60 - i
                    });
                }
            }
            return results;
        }

        private static IReadOnlyList<SearchResultItem> SearchEs(string query)
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo("es.exe", "-n 50 " + Quote(query))
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return new SearchResultItem[0];
                    }
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    List<SearchResultItem> results = new List<SearchResultItem>();
                    foreach (string line in output.Split(new[] { '\r', '\n' },
                        StringSplitOptions.RemoveEmptyEntries))
                    {
                        results.Add(new SearchResultItem
                        {
                            Id = line,
                            Title = Path.GetFileName(line),
                            Subtitle = line,
                            Kind = "Файл",
                            ResultKind = SearchResultKind.File,
                            Score = 55
                        });
                    }
                    return results;
                }
            }
            catch (Exception)
            {
                return new SearchResultItem[0];
            }
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
