using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hub7.Core.Abstractions;
using Hub7.Core.Models;

namespace Hub7.Core.Services
{
    public sealed class AppsProvider : ISearchProvider
    {
        private readonly Hub7Config config;
        private readonly IProcessService processService;

        public AppsProvider(Hub7Config config, IProcessService processService)
        {
            this.config = config ?? new Hub7Config();
            this.processService = processService;
        }

        public string Name { get { return "Приложения"; } }

        public Task<IReadOnlyList<SearchResultItem>> SearchAsync(
            string query, CancellationToken cancellationToken)
        {
            IEnumerable<AppEntry> apps = config.Apps ?? new List<AppEntry>();
            List<SearchResultItem> results = apps
                .Where(app => app != null &&
                              ((app.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                               (app.Path ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                .Select(app => new SearchResultItem
                {
                    Id = app.Id,
                    Title = app.Name,
                    Subtitle = app.Path,
                    Kind = "Приложение",
                    ResultKind = SearchResultKind.App,
                    Score = 80,
                    Action = delegate
                    {
                        if (processService != null)
                        {
                            processService.Start(app);
                        }
                    }
                })
                .ToList();
            return Task.FromResult<IReadOnlyList<SearchResultItem>>(results);
        }
    }

    public sealed class ModesProvider : ISearchProvider
    {
        private readonly Hub7Config config;

        public ModesProvider(Hub7Config config)
        {
            this.config = config ?? new Hub7Config();
        }

        public string Name { get { return "Режимы"; } }

        public Task<IReadOnlyList<SearchResultItem>> SearchAsync(
            string query, CancellationToken cancellationToken)
        {
            List<SearchResultItem> results = (config.Modes ?? new List<Mode>())
                .Where(mode => mode != null &&
                              (mode.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(mode => new SearchResultItem
                {
                    Id = mode.Id,
                    Title = mode.Name,
                    Subtitle = mode.Hotkey,
                    Kind = "Режим",
                    ResultKind = SearchResultKind.Mode,
                    Score = 75
                })
                .ToList();
            return Task.FromResult<IReadOnlyList<SearchResultItem>>(results);
        }
    }

    public sealed class SnippetsProvider : ISearchProvider
    {
        private readonly Hub7Config config;

        public SnippetsProvider(Hub7Config config)
        {
            this.config = config ?? new Hub7Config();
        }

        public string Name { get { return "Сниппеты"; } }

        public Task<IReadOnlyList<SearchResultItem>> SearchAsync(
            string query, CancellationToken cancellationToken)
        {
            List<SearchResultItem> results = (config.Snippets ?? new List<Snippet>())
                .Where(snippet => snippet != null &&
                    (((snippet.Tag ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                     ((snippet.Title ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                     ((snippet.Text ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)))
                .Select(snippet => new SearchResultItem
                {
                    Id = snippet.Id,
                    Title = snippet.Title,
                    Subtitle = snippet.Tag,
                    Kind = "Сниппет",
                    ResultKind = SearchResultKind.Snippet,
                    Score = 70
                })
                .ToList();
            return Task.FromResult<IReadOnlyList<SearchResultItem>>(results);
        }
    }

    public sealed class CommandsProvider : ISearchProvider
    {
        public string Name { get { return "Команды"; } }

        public Task<IReadOnlyList<SearchResultItem>> SearchAsync(
            string query, CancellationToken cancellationToken)
        {
            string[] commands = { "> vpn on", "> vpn off", "> music play", "> music pause", "> music next", "> music prev" };
            List<SearchResultItem> results = commands
                .Where(command => command.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(command => new SearchResultItem
                {
                    Id = command,
                    Title = command,
                    Subtitle = "Команда",
                    Kind = "Команда",
                    ResultKind = SearchResultKind.Command,
                    Score = 65
                })
                .ToList();
            return Task.FromResult<IReadOnlyList<SearchResultItem>>(results);
        }
    }
}
