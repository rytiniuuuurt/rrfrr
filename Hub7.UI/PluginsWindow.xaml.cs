using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Hub7.UI
{
    public partial class PluginsWindow : Window
    {
        public PluginsWindow()
        {
            InitializeComponent();
            Refresh();
        }

        private void Refresh()
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "plugins");
            Directory.CreateDirectory(directory);
            PluginsList.ItemsSource = Directory.GetFiles(directory, "*.dll");
            int count = PluginsList.Items.Count;
            PluginStatus.Text = "Плагинов установлено " + count +
                                " · Активно " + count +
                                " · API 1.0 · Память " +
                                (GC.GetTotalMemory(false) / 1024 / 1024) + " МБ";
        }

        private void OpenFolderClick(object sender, RoutedEventArgs e)
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "plugins");
            Directory.CreateDirectory(directory);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + directory + "\"");
        }

        private void ReloadClick(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        private void InstallClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "Плагин (*.dll;*.zip)|*.dll;*.zip",
                Multiselect = false
            };
            if (dialog.ShowDialog() == true)
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Hub7", "plugins");
                Directory.CreateDirectory(directory);
                File.Copy(dialog.FileName,
                    Path.Combine(directory, Path.GetFileName(dialog.FileName)), true);
                Refresh();
            }
        }

        private void PluginSearchChanged(object sender, TextChangedEventArgs e)
        {
            string query = PluginSearchBox.Text ?? string.Empty;
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "plugins");
            if (!Directory.Exists(directory))
            {
                return;
            }
            PluginsList.ItemsSource = Array.FindAll(
                Directory.GetFiles(directory, "*.dll"),
                path => string.IsNullOrEmpty(query) ||
                        Path.GetFileName(path).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
