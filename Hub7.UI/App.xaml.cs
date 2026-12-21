using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Forms;
using Hub7.Core.Abstractions;
using Hub7.Core.Models;
using Hub7.Core.Services;
using Hub7.UI.ViewModels;
using Hub7.Integrations.Everything;

namespace Hub7.UI
{
    public partial class App : System.Windows.Application
    {
        private NotifyIcon notifyIcon;
        private MainViewModel mainViewModel;
        private MainWindow mainWindow;
        private SearchWindow searchWindow;
        private SearchService searchService;
        private Mutex instanceMutex;
        private FileLogger logger;
        private bool notificationsPaused;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            instanceMutex = new Mutex(false, @"Global\Hub7_SingleInstance");
            bool ownsMutex = instanceMutex.WaitOne(0, false);
            if (!ownsMutex)
            {
                System.Windows.MessageBox.Show("Hub7 уже запущен.", "Hub7",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            logger = new FileLogger();
            DispatcherUnhandledException += AppDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += AppDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += TaskSchedulerUnobservedTaskException;

            ILogger coreLogger = new NullLogger();
            ConfigService configService = new ConfigService(coreLogger);
            Hub7Config config = configService.Load();
            IProcessService processService = new ProcessService(coreLogger);
            IconService iconService = new IconService();
            mainViewModel = new MainViewModel(config, processService, iconService);
            ISearchProvider[] providers =
            {
                new FilesProvider(),
                new AppsProvider(config, processService),
                new ModesProvider(config),
                new CommandsProvider(),
                new SnippetsProvider(config)
            };
            searchService = new SearchService(providers);

            mainWindow = new MainWindow();
            mainWindow.DataContext = mainViewModel;
            mainWindow.Show();
            RegisterMainHotkey();
            mainViewModel.Start();

            notifyIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(Color.LimeGreen),
                Text = "Hub7 — активный режим: нет, VPN: выключен",
                Visible = true,
                ContextMenu = new ContextMenu(new[]
                {
                    new MenuItem("Открыть", OnOpen),
                    new MenuItem("Поиск", OnOpenSearch),
                    new MenuItem("История буфера", OnOpenClipboard),
                    new MenuItem("Режимы", new[]
                    {
                        new MenuItem("Редактор режимов", OnOpenModes)
                    }),
                    new MenuItem("Музыка", new[]
                    {
                        new MenuItem("Открыть плеер", OnOpenMusic),
                        new MenuItem("Пауза/воспроизведение", OnMusicMissing)
                    }),
                    new MenuItem("VPN", OnOpenVpn),
                    new MenuItem("Minecraft", OnOpenMinecraft),
                    new MenuItem("Плагины", OnOpenPlugins),
                    new MenuItem("-"),
                    new MenuItem("Пауза уведомлений", OnToggleNotifications),
                    new MenuItem("Открыть папку логов", OnOpenLogs),
                    new MenuItem("Открыть папку VPN", OnOpenVpnFolder),
                    new MenuItem("Открыть папку бэкапов MC", OnOpenMcBackupsFolder),
                    new MenuItem("Открыть папку плагинов", OnOpenPluginsFolder),
                    new MenuItem("Открыть папку скриншотов", OnOpenScreenshotsFolder),
                    new MenuItem("Выход", OnExit)
                })
            };
            notifyIcon.DoubleClick += OnOpen;
        }

        private void ShowBalloon(string title, string text)
        {
            if (notifyIcon != null && !notificationsPaused)
            {
                notifyIcon.ShowBalloonTip(3000, title, text, ToolTipIcon.Info);
            }
        }

        private static System.Drawing.Icon CreateTrayIcon(Color statusColor)
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.DrawIcon(SystemIcons.Application, new Rectangle(0, 0, 28, 28));
                using (SolidBrush brush = new SolidBrush(statusColor))
                using (Pen pen = new Pen(Color.White))
                {
                    graphics.FillEllipse(brush, 22, 22, 9, 9);
                    graphics.DrawEllipse(pen, 22, 22, 9, 9);
                }
                IntPtr handle = bitmap.GetHicon();
                return System.Drawing.Icon.FromHandle(handle);
            }
        }

        private void RegisterMainHotkey()
        {
            HwndSource source = PresentationSource.FromVisual(mainWindow) as HwndSource;
            if (source == null)
            {
                source = HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(mainWindow).Handle);
            }
            if (source == null)
            {
                return;
            }
            source.AddHook(MainWindowHook);
            HotkeyParser parser = new HotkeyParser();
            uint modifiers;
            uint key;
            if (parser.TryParse("Ctrl+Alt+0", out modifiers, out key) &&
                !RegisterHotKey(source.Handle, 7001, modifiers, key))
            {
                logger.Warn("Не удалось зарегистрировать хоткей Ctrl+Alt+0.");
            }
            if (parser.TryParse("Ctrl+Space", out modifiers, out key) &&
                !RegisterHotKey(source.Handle, 7002, modifiers, key))
            {
                logger.Warn("Не удалось зарегистрировать хоткей Ctrl+Space.");
            }
            if (parser.TryParse("Ctrl+Alt+V", out modifiers, out key) &&
                !RegisterHotKey(source.Handle, 7003, modifiers, key))
            {
                logger.Warn("Не удалось зарегистрировать хоткей Ctrl+Alt+V.");
            }

            for (int i = 1; i <= 6; i++)
            {
                int id = 7100 + i;
                if (parser.TryParse("Ctrl+Alt+" + i, out modifiers, out key) &&
                    !RegisterHotKey(source.Handle, id, modifiers, key))
                {
                    logger.Warn("Не удалось зарегистрировать хоткей Ctrl+Alt+" + i + ".");
                }
            }
        }

        private IntPtr MainWindowHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int wmHotkey = 0x0312;
            if (msg == wmHotkey && wParam.ToInt32() == 7001)
            {
                if (mainWindow.IsVisible)
                {
                    mainWindow.Hide();
                }
                else
                {
                    mainWindow.Show();
                    mainWindow.Activate();
                }
                handled = true;
            }
            else if (msg == wmHotkey && wParam.ToInt32() == 7002)
            {
                if (searchWindow == null)
                {
                    searchWindow = new SearchWindow(searchService);
                    searchWindow.Owner = mainWindow;
                }
                if (searchWindow.IsVisible)
                {
                    searchWindow.Hide();
                }
                else
                {
                    searchWindow.Show();
                    searchWindow.Activate();
                }
                handled = true;
            }
            else if (msg == wmHotkey && wParam.ToInt32() == 7003)
            {
                ClipboardWindow window = new ClipboardWindow();
                window.Owner = mainWindow;
                window.Show();
                window.Activate();
                handled = true;
            }
            else if (msg == wmHotkey)
            {
                int hotkeyId = wParam.ToInt32();
                if (hotkeyId >= 7101 && hotkeyId <= 7106)
                {
                    int modeIndex = hotkeyId - 7101;
                    if (mainViewModel != null && modeIndex < mainViewModel.Modes.Count)
                    {
                        mainViewModel.ActivateModeByIndex(modeIndex);
                    }
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void AppDispatcherUnhandledException(object sender,
            System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            logger.Error(e.Exception.ToString());
            e.Handled = true;
        }

        private void AppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = e.ExceptionObject as Exception;
            logger.Error(exception != null ? exception.ToString() : "Неизвестное необработанное исключение.");
        }

        private void TaskSchedulerUnobservedTaskException(object sender,
            UnobservedTaskExceptionEventArgs e)
        {
            logger.Error(e.Exception.ToString());
            e.SetObserved();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (mainViewModel != null)
            {
                mainViewModel.Dispose();
            }

            if (notifyIcon != null)
            {
                notifyIcon.Visible = false;
                notifyIcon.Dispose();
                notifyIcon = null;
            }

            if (instanceMutex != null)
            {
                instanceMutex.Close();
                instanceMutex = null;
            }
            base.OnExit(e);
        }

        private void OnOpen(object sender, EventArgs e)
        {
            if (mainWindow == null)
            {
                mainWindow = new MainWindow();
                mainWindow.DataContext = mainViewModel;
                mainWindow.Show();
            }
            else
            {
                if (!mainWindow.IsVisible)
                {
                    mainWindow.Show();
                }

                mainWindow.Activate();
                if (mainViewModel != null)
                {
                    mainViewModel.Start();
                }
            }
        }

        private void OnExit(object sender, EventArgs e)
        {
            Shutdown();
        }

        private void OnClipboardMissing(object sender, EventArgs e)
        {
            logger.Warn("Окно истории буфера ещё не реализовано.");
        }

        private void OnOpenClipboard(object sender, EventArgs e)
        {
            ClipboardWindow window = new ClipboardWindow();
            window.Owner = mainWindow;
            window.Show();
        }

        private void OnOpenSearch(object sender, EventArgs e)
        {
            if (searchWindow == null)
            {
                searchWindow = new SearchWindow(searchService);
                searchWindow.Owner = mainWindow;
            }
            if (!searchWindow.IsVisible)
            {
                searchWindow.Show();
            }
            searchWindow.Activate();
        }

        private void OnOpenModes(object sender, EventArgs e)
        {
            ModeEditorWindow window = new ModeEditorWindow(
                mainViewModel != null ? mainViewModel.Config : new ConfigService(new NullLogger()).Load());
            window.Owner = mainWindow;
            window.Show();
        }

        private void OnToggleNotifications(object sender, EventArgs e)
        {
            notificationsPaused = !notificationsPaused;
            MenuItem item = sender as MenuItem;
            if (item != null)
            {
                item.Checked = notificationsPaused;
            }
        }

        private void OnMusicMissing(object sender, EventArgs e)
        {
            logger.Warn("Музыкальный плеер ещё не реализован.");
        }

        private void OnOpenMusic(object sender, EventArgs e)
        {
            MusicWindow window = new MusicWindow();
            window.Owner = mainWindow;
            window.Show();
        }

        private void OnOpenVpn(object sender, EventArgs e)
        {
            VpnWindow window = new VpnWindow();
            window.Owner = mainWindow;
            window.Show();
        }

        private void OnOpenMinecraft(object sender, EventArgs e)
        {
            MinecraftWindow window = new MinecraftWindow(new ConfigService(new NullLogger()).Load());
            window.Owner = mainWindow;
            window.Show();
        }

        private void OnOpenPlugins(object sender, EventArgs e)
        {
            PluginsWindow window = new PluginsWindow();
            window.Owner = mainWindow;
            window.Show();
        }

        private void OnOpenLogs(object sender, EventArgs e)
        {
            string directory = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7",
                "logs");
            System.IO.Directory.CreateDirectory(directory);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + directory + "\"");
        }

        private void OpenAppDataFolder(string name)
        {
            string directory = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Hub7", name);
            System.IO.Directory.CreateDirectory(directory);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + directory + "\"");
        }

        private void OnOpenVpnFolder(object sender, EventArgs e) { OpenAppDataFolder("vpn"); }
        private void OnOpenMcBackupsFolder(object sender, EventArgs e) { OpenAppDataFolder("mc-backups"); }
        private void OnOpenPluginsFolder(object sender, EventArgs e) { OpenAppDataFolder("plugins"); }
        private void OnOpenScreenshotsFolder(object sender, EventArgs e) { OpenAppDataFolder("screenshots"); }
    }
}
