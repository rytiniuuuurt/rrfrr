using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media;
using Hub7.UI.ViewModels;
using Hub7.Core.Abstractions;
using Hub7.Core.Services;
using Hub7.Core.Models;
using Hub7.Integrations.Vpn;

namespace Hub7.UI
{
    public partial class MainWindow : Window
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int HTCLIENT = 1;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;
        private HwndSource hwndSource;

        private readonly WireGuardVpnProvider vpnProvider = new WireGuardVpnProvider();
        private readonly DispatcherTimer nowPlayingTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        private readonly DispatcherTimer edgeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        private double edgePhase;

        public MainWindow()
        {
            InitializeComponent();
            AutostartService autostart = new AutostartService();
            AutostartCheckBox.IsChecked = autostart.IsEnabled;
            Loaded += MainWindowLoaded;
            nowPlayingTimer.Tick += NowPlayingTick;
            nowPlayingTimer.Start();
            edgeTimer.Tick += EdgeLightTick;
            edgeTimer.Start();
        }

        private void AutostartChanged(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel == null)
            {
                return;
            }
            bool enabled = AutostartCheckBox.IsChecked == true;
            new AutostartService().SetEnabled(enabled);
            viewModel.Config.Settings.StartWithWindows = enabled;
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
            WindowInteropHelper interopHelper = new WindowInteropHelper(this);
            hwndSource = HwndSource.FromHwnd(interopHelper.Handle);
            if (hwndSource != null)
            {
                hwndSource.AddHook(WindowResizeHook);
            }
            UpdateEdgeLight();
        }

        private IntPtr WindowResizeHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != WM_NCHITTEST)
            {
                return IntPtr.Zero;
            }

            Point screenPoint = PointFromScreen(new Point(
                (short)(lParam.ToInt32() & 0xffff),
                (short)((lParam.ToInt32() >> 16) & 0xffff)));
            const double edge = 6;
            bool left = screenPoint.X <= edge;
            bool right = screenPoint.X >= ActualWidth - edge;
            bool top = screenPoint.Y <= edge;
            bool bottom = screenPoint.Y >= ActualHeight - edge;

            int hitTest;
            if (left && top)
            {
                hitTest = HTTOPLEFT;
            }
            else if (right && top)
            {
                hitTest = HTTOPRIGHT;
            }
            else if (left && bottom)
            {
                hitTest = HTBOTTOMLEFT;
            }
            else if (right && bottom)
            {
                hitTest = HTBOTTOMRIGHT;
            }
            else if (left)
            {
                hitTest = HTLEFT;
            }
            else if (right)
            {
                hitTest = HTRIGHT;
            }
            else if (top)
            {
                hitTest = HTTOP;
            }
            else if (bottom)
            {
                hitTest = HTBOTTOM;
            }
            else
            {
                return IntPtr.Zero;
            }

            handled = true;
            return new IntPtr(hitTest);
        }

        private void EdgeLightTick(object sender, EventArgs e)
        {
            edgePhase += 5.5;
            UpdateEdgeLight();
        }

        private void UpdateEdgeLight()
        {
            Canvas canvas = EdgeLight != null ? EdgeLight.Parent as Canvas : null;
            Grid host = canvas != null ? canvas.Parent as Grid : null;
            if (host == null)
            {
                return;
            }

            double width = host.ActualWidth;
            double height = host.ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            double perimeter = 2 * (width + height);
            double position = edgePhase % perimeter;
            double x;
            double y;
            if (position < width)
            {
                x = position;
                y = -65;
            }
            else if (position < width + height)
            {
                x = width - 65;
                y = position - width;
            }
            else if (position < width * 2 + height)
            {
                x = width - (position - (width + height));
                y = height - 65;
            }
            else
            {
                x = -65;
                y = height - (position - (width * 2 + height));
            }

            Canvas.SetLeft(EdgeLight, x);
            Canvas.SetTop(EdgeLight, y);
        }

        private void NowPlayingTick(object sender, EventArgs e)
        {
            MusicWindow musicWindow = null;
            foreach (Window window in Application.Current.Windows)
            {
                musicWindow = window as MusicWindow;
                if (musicWindow != null)
                {
                    break;
                }
            }
            if (musicWindow == null)
            {
                NowPlayingTitle.Text = "Нет воспроизведения";
                NowPlayingArtist.Text = "Откройте плеер";
                NowPlayingTime.Text = "00:00 / 00:00";
                StatusMusicText.Text = "Музыка: стоп";
                NowPlayingPosition.IsEnabled = false;
                NowPlayingPrevButton.IsEnabled = false;
                NowPlayingPlayButton.IsEnabled = false;
                NowPlayingNextButton.IsEnabled = false;
                UpdateStatusApps();
                return;
            }

            NowPlayingTitle.Text = musicWindow.CurrentTrackTitle;
            NowPlayingArtist.Text = musicWindow.IsPlaying ? "Воспроизведение" : "Пауза";
            NowPlayingTime.Text = FormatDuration(musicWindow.PositionSeconds) +
                                  " / " + FormatDuration(musicWindow.DurationSeconds);
            NowPlayingPosition.IsEnabled = musicWindow.DurationSeconds > 0;
            NowPlayingPosition.Maximum = Math.Max(1, musicWindow.DurationSeconds);
            NowPlayingPosition.Value = Math.Min(NowPlayingPosition.Maximum, musicWindow.PositionSeconds);
            NowPlayingPlayButton.Content = musicWindow.IsPlaying ? "Ⅱ" : "▶";
            bool hasTrack = musicWindow.DurationSeconds > 0;
            NowPlayingPrevButton.IsEnabled = hasTrack;
            NowPlayingPlayButton.IsEnabled = hasTrack;
            NowPlayingNextButton.IsEnabled = hasTrack;
            StatusMusicText.Text = musicWindow.IsPlaying
                ? "Музыка: " + musicWindow.CurrentTrackTitle
                : "Музыка: пауза";
            UpdateStatusApps();
        }

        private void UpdateStatusApps()
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            int count = viewModel == null
                ? 0
                : viewModel.Tiles.Count(item => item.IsRunning);
            StatusAppsText.Text = count == 1
                ? "1 приложение активно"
                : count >= 2 && count <= 4
                    ? count + " приложения активны"
                    : count + " приложений активны";
        }

        private void OpenLogsClick(object sender, RoutedEventArgs e)
        {
            string directory = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", "logs");
            System.IO.Directory.CreateDirectory(directory);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + directory + "\"");
        }

        private void StatusVpnClick(object sender, RoutedEventArgs e)
        {
            VpnToggleClick(this, new RoutedEventArgs());
        }

        private static string FormatDuration(double seconds)
        {
            int value = (int)Math.Max(0, seconds);
            return TimeSpan.FromSeconds(value).ToString(@"mm\:ss");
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

        private void HideNowPlayingPanel(object sender, RoutedEventArgs e)
        {
            NowPlayingPanel.Visibility = Visibility.Collapsed;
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
                Window existing = FindWindow(typeof(ModeEditorWindow));
                if (existing != null)
                {
                    existing.Activate();
                    return;
                }
                ModeEditorWindow window = new ModeEditorWindow(viewModel.Config);
                window.Owner = this;
                window.Show();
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
            SearchWindow existing = FindWindow(typeof(SearchWindow)) as SearchWindow;
            if (existing != null)
            {
                existing.Show();
                existing.Activate();
                TextBox queryBox = existing.FindName("QueryBox") as TextBox;
                if (queryBox != null)
                {
                    queryBox.Focus();
                }
                return;
            }
            SearchWindow window = new SearchWindow(new SearchService(new ISearchProvider[0]));
            window.Owner = this;
            window.Show();
        }

        private void OpenClipboardClick(object sender, RoutedEventArgs e)
        {
            ShowSingle(typeof(ClipboardWindow), () => new ClipboardWindow());
        }

        private void OpenVpnClick(object sender, RoutedEventArgs e)
        {
            ShowSingle(typeof(VpnWindow), () => new VpnWindow());
        }

        private void OpenMusicClick(object sender, RoutedEventArgs e)
        {
            ShowSingle(typeof(MusicWindow), () => new MusicWindow());
        }

        private void OpenMinecraftClick(object sender, RoutedEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            ShowSingle(typeof(MinecraftWindow), () =>
                new MinecraftWindow(viewModel != null ? viewModel.Config : null));
        }

        private void OpenPluginsClick(object sender, RoutedEventArgs e)
        {
            ShowSingle(typeof(PluginsWindow), () => new PluginsWindow());
        }

        private void ShowSingle(Type windowType, Func<Window> createWindow)
        {
            Window window = null;
            foreach (Window candidate in Application.Current.Windows)
            {
                if (windowType.IsInstanceOfType(candidate))
                {
                    window = candidate;
                    break;
                }
            }
            if (window != null)
            {
                if (!window.IsVisible)
                {
                    window.Show();
                }
                window.Activate();
                return;
            }
            window = createWindow();
            window.Owner = this;
            window.Show();
        }

        private void VpnToggleClick(object sender, RoutedEventArgs e)
        {
            Task ignored = ToggleVpnAsync();
        }

        private async Task ToggleVpnAsync()
        {
            try
            {
                MainViewModel viewModel = DataContext as MainViewModel;
                Hub7Config config = viewModel != null ? viewModel.Config : null;
                VpnConfig vpn = config != null && config.VpnConfigs != null
                    ? config.VpnConfigs.FirstOrDefault(
                        item => item != null && !string.IsNullOrWhiteSpace(item.Path))
                    : null;
                if (vpn == null)
                {
                    SetVpnStatus("VPN: нет конфигурации", false);
                    OpenVpnClick(this, new RoutedEventArgs());
                    return;
                }

                VpnStatus status = vpnProvider.Status == VpnStatus.Connected
                    ? await vpnProvider.DisconnectAsync(vpn.Name)
                    : await vpnProvider.ConnectAsync(vpn.Path);
                SetVpnStatus(
                    status == VpnStatus.Connected
                        ? "VPN: подключён (" + vpn.Name + ")"
                        : status == VpnStatus.Error ? "VPN: ошибка" : "VPN: выключен",
                    status == VpnStatus.Connected);
            }
            catch (Exception exception)
            {
                SetVpnStatus("VPN: ошибка", false);
                System.Diagnostics.Trace.WriteLine(exception.ToString());
            }
        }

        private void SetVpnStatus(string text, bool enabled)
        {
            VpnStatusText.Text = text;
            VpnToggleThumb.Margin = enabled
                ? new Thickness(18, 1, 2, 1)
                : new Thickness(2, 1, 18, 1);
            VpnToggleThumb.Fill = enabled
                ? Brushes.White
                : Brushes.White;
            VpnToggleTrack.Background = enabled
                ? new SolidColorBrush(Color.FromRgb(0, 122, 204))
                : new SolidColorBrush(Color.FromRgb(58, 65, 74));
        }

        private static Window FindWindow(Type windowType)
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (windowType.IsInstanceOfType(window))
                {
                    return window;
                }
            }
            return null;
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }
    }
}
