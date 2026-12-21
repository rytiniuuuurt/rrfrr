using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Hub7.Core.Services;

namespace Hub7.UI
{
    public partial class ClipboardWindow : Window
    {
        private readonly ClipboardHistoryService service;
        private List<ClipboardEntry> entries;

        public ClipboardWindow()
        {
            InitializeComponent();
            service = new ClipboardHistoryService();
            entries = service.GetHistory();
            Refresh();
        }

        private void Refresh()
        {
            EntriesList.ItemsSource = entries
                .Select(entry => entry.Text)
                .ToArray();
        }

        private void SearchChanged(object sender, TextChangedEventArgs e)
        {
            string query = SearchBox.Text ?? string.Empty;
            EntriesList.ItemsSource = entries
                .Where(entry => string.IsNullOrEmpty(query) ||
                                (entry.Text ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(entry => entry.Text)
                .ToArray();
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
