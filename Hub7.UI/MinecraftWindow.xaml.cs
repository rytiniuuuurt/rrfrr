using System;
using System.Linq;
using System.Windows;
using Hub7.Core.Abstractions;
using Hub7.Core.Models;
using Hub7.Core.Services;

namespace Hub7.UI
{
    public partial class MinecraftWindow : Window
    {
        public MinecraftWindow(Hub7Config config)
        {
            InitializeComponent();
            ProfilesList.ItemsSource = (config != null && config.MinecraftProfiles != null)
                ? config.MinecraftProfiles.Select(profile => profile.Name).ToArray()
                : new string[0];
        }

        private void RefreshClick(object sender, RoutedEventArgs e)
        {
            ConfigService service = new ConfigService(new NullLogger());
            Hub7Config config = service.Load();
            ProfilesList.ItemsSource = config.MinecraftProfiles != null
                ? config.MinecraftProfiles.Select(profile => profile.Name).ToArray()
                : new string[0];
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
