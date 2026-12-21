using System;
using System.IO;
using System.Windows;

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
        }

        private void OpenFolderClick(object sender, RoutedEventArgs e)
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "plugins");
            Directory.CreateDirectory(directory);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + directory + "\"");
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
