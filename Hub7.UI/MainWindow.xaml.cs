using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Hub7.UI.ViewModels;
using Hub7.Core.Abstractions;
using Hub7.Core.Services;

namespace Hub7.UI
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindowLoaded;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.Stop();
            }

            Hide();
        }

        private void MainWindowLoaded(object sender, RoutedEventArgs e)
        {
            ThicknessAnimation ambientAnimation = new ThicknessAnimation(
                new Thickness(-120, -120, 0, 0),
                new Thickness(-40, 30, 0, 0),
                new Duration(TimeSpan.FromSeconds(20)));
            ambientAnimation.AutoReverse = true;
            ambientAnimation.RepeatBehavior = RepeatBehavior.Forever;
            AmbientOne.BeginAnimation(MarginProperty, ambientAnimation);
        }

        private void TitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
            }
            else
            {
                DragMove();
            }
        }

        private void MinimizeClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeClick(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Hide();
        }

        private void EditModesClick(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel == null)
            {
                return;
            }

            try
            {
                ModeEditorWindow window = new ModeEditorWindow(viewModel.Config);
                window.Owner = this;
                window.ShowDialog();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.WriteLine(exception.ToString());
                MessageBox.Show("Не удалось открыть редактор режимов: " + exception.Message,
                    "Hub7", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenSearchClick(object sender, RoutedEventArgs e)
        {
            new SearchWindow(new SearchService(new ISearchProvider[0])).Show();
        }

        private void OpenClipboardClick(object sender, RoutedEventArgs e)
        {
            new ClipboardWindow().Show();
        }

        private void OpenVpnClick(object sender, RoutedEventArgs e)
        {
            new VpnWindow().Show();
        }

        private void OpenMusicClick(object sender, RoutedEventArgs e)
        {
            new MusicWindow().Show();
        }

        private void OpenMinecraftClick(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            new MinecraftWindow(viewModel != null ? viewModel.Config : null).Show();
        }

        private void OpenPluginsClick(object sender, RoutedEventArgs e)
        {
            new PluginsWindow().Show();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }
    }
}
