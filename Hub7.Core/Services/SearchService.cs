using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Hub7.Core.Services
{
    public enum SearchResultKind
    {
        File,
        App,
        Command,
        Snippet,
        Mode
    }

    public interface ISearchProvider
    {
        string Name { get; }
        Task<IReadOnlyList<SearchResultItem>> SearchAsync(string query, CancellationToken cancellationToken);
    }

    public sealed class SearchResultItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Kind { get; set; }
        public SearchResultKind ResultKind { get; set; }
        public double Score { get; set; }
        public Action Action { get; set; }
    }

    public sealed class SearchService
    {
        private readonly IEnumerable<ISearchProvider> providers;

        public SearchService(IEnumerable<ISearchProvider> providers)
        {
            this.providers = providers ?? Enumerable.Empty<ISearchProvider>();
        }

        public async Task<IReadOnlyList<SearchResultItem>> SearchAsync(string query, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new SearchResultItem[0];
            }

            List<SearchResultItem> results = new List<SearchResultItem>();
            foreach (ISearchProvider provider in providers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyList<SearchResultItem> providerResults =
                    await provider.SearchAsync(query, cancellationToken).ConfigureAwait(false);
                if (providerResults != null)
                {
                    results.AddRange(providerResults);
                }
            }
            return results.OrderByDescending(item => item.Score).Take(50).ToList();
        }
    }
}
