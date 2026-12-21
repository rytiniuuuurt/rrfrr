using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Hub7.Core.Services;

namespace Hub7.UI
{
    public partial class SearchWindow : Window
    {
        private readonly SearchService searchService;
        private CancellationTokenSource cancellation;

        public SearchWindow(SearchService searchService)
        {
            InitializeComponent();
            this.searchService = searchService ?? new SearchService(new ISearchProvider[0]);
            Loaded += SearchWindowLoaded;
        }

        private void SearchWindowLoaded(object sender, RoutedEventArgs e)
        {
            BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(150))));
        }

        private void QueryChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            _ = SearchChangedAsync();
        }

        private async Task SearchChangedAsync()
        {
            if (cancellation != null)
            {
                cancellation.Cancel();
            }
            cancellation = new CancellationTokenSource();
            try
            {
                IReadOnlyList<SearchResultItem> results =
                    await searchService.SearchAsync(QueryBox.Text, cancellation.Token);
                ResultsList.ItemsSource = results;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.WriteLine(exception.ToString());
            }
        }

        private void ResultsKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SearchResultItem item = ResultsList.SelectedItem as SearchResultItem;
                if (item != null && item.Action != null)
                {
                    item.Action();
                    Hide();
                }
            }
            else if (e.Key == Key.Escape)
            {
                Hide();
            }
        }
    }
}
