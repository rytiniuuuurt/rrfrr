using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Hub7.Core.Abstractions;
using Hub7.Core.Models;
using Hub7.Core.Services;

namespace Hub7.UI.ViewModels
{
    /// <summary>Модель представления главного окна Hub7.</summary>
    public sealed class MainViewModel : ObservableObject, IDisposable
    {
        private readonly Hub7Config config;
        private readonly IProcessService processService;
        private readonly IconService iconService;
        private readonly DispatcherTimer refreshTimer;
        private ModeViewModel selectedMode;

        public Hub7Config Config
        {
            get { return config; }
        }

        /// <summary>Создаёт модель главного окна.</summary>
        public MainViewModel(
            Hub7Config config,
            IProcessService processService,
            IconService iconService)
        {
            this.config = config ?? throw new ArgumentNullException("config");
            this.processService = processService ?? throw new ArgumentNullException("processService");
            this.iconService = iconService ?? throw new ArgumentNullException("iconService");

            EnsureDefaultModes(this.config);

            Tiles = new ObservableCollection<AppTileViewModel>();
            Modes = new ObservableCollection<ModeViewModel>();
            RefreshCommand = new RelayCommand(_ => Refresh());
            ActivateModeCommand = new RelayCommand(parameter => ActivateMode(parameter as ModeViewModel));

            foreach (AppEntry app in this.config.Apps)
            {
                Tiles.Add(new AppTileViewModel(app, this.processService, this.iconService));
            }
            foreach (Mode mode in this.config.Modes)
            {
                Modes.Add(new ModeViewModel(mode));
            }
            if (Modes.Count > 0)
            {
                ActivateMode(Modes[0]);
            }

            refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            refreshTimer.Tick += OnRefreshTick;
        }

        private static void EnsureDefaultModes(Hub7Config config)
        {
            if (config == null)
            {
                return;
            }
            if (config.Modes == null)
            {
                config.Modes = new System.Collections.Generic.List<Mode>();
            }

            string[] names = { "Играть", "Работа", "Разработка", "Медиа", "Отдых", "Без тишины" };
            for (int i = 0; i < names.Length; i++)
            {
                bool exists = false;
                foreach (Mode mode in config.Modes)
                {
                    if (mode != null && string.Equals(mode.Name, names[i], StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    config.Modes.Add(new Mode
                    {
                        Id = "mode-" + (i + 1),
                        Name = names[i],
                        Hotkey = "Ctrl+Alt+" + (i + 1)
                    });
                }
            }
        }

        /// <summary>Плитки приложений.</summary>
        public ObservableCollection<AppTileViewModel> Tiles { get; private set; }

        public ObservableCollection<ModeViewModel> Modes { get; private set; }

        public ModeViewModel SelectedMode
        {
            get { return selectedMode; }
            private set { SetProperty(ref selectedMode, value, "SelectedMode"); }
        }

        public ICommand ActivateModeCommand { get; private set; }

        /// <summary>Команда принудительного обновления.</summary>
        public ICommand RefreshCommand { get; private set; }

        /// <summary>Запускает периодическое обновление.</summary>
        public void Start()
        {
            refreshTimer.Start();
        }

        /// <summary>Останавливает периодическое обновление.</summary>
        public void Stop()
        {
            refreshTimer.Stop();
        }

        /// <summary>Останавливает таймер и освобождает его подписку.</summary>
        public void Dispose()
        {
            refreshTimer.Stop();
            refreshTimer.Tick -= OnRefreshTick;
        }

        /// <summary>Обновляет все плитки.</summary>
        public void Refresh()
        {
            foreach (AppTileViewModel tile in Tiles)
            {
                tile.Refresh();
            }
        }

        private void ActivateMode(ModeViewModel mode)
        {
            if (mode == null)
            {
                return;
            }
            foreach (ModeViewModel item in Modes)
            {
                item.IsActive = ReferenceEquals(item, mode);
            }
            SelectedMode = mode;
        }

        public void ActivateModeByIndex(int index)
        {
            if (index >= 0 && index < Modes.Count)
            {
                ActivateMode(Modes[index]);
            }
        }

        private void OnRefreshTick(object sender, EventArgs e)
        {
            Refresh();
        }
    }

    public sealed class ModeViewModel : ObservableObject
    {
        private readonly Mode mode;
        private bool isActive;

        public ModeViewModel(Mode mode)
        {
            this.mode = mode ?? throw new ArgumentNullException("mode");
        }

        public Mode Mode
        {
            get { return mode; }
        }

        public string Name
        {
            get { return mode.Name; }
        }

        public string Hotkey
        {
            get { return mode.Hotkey; }
        }

        public Brush AccentBrush
        {
            get
            {
                try
                {
                    object value = ColorConverter.ConvertFromString(
                        string.IsNullOrEmpty(mode.AccentColor) ? "#007ACC" : mode.AccentColor);
                    return new SolidColorBrush(value is Color ? (Color)value : Colors.DodgerBlue);
                }
                catch
                {
                    return new SolidColorBrush(Color.FromRgb(0, 122, 204));
                }
            }
        }

        public bool IsActive
        {
            get { return isActive; }
            set { SetProperty(ref isActive, value, "IsActive"); }
        }
    }
}
