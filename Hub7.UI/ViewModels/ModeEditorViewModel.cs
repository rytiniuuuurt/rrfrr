using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Hub7.Core.Models;

namespace Hub7.UI.ViewModels
{
    public sealed class ModeEditorViewModel : ObservableObject
    {
        private readonly Hub7Config config;
        private Mode selectedMode;

        public ModeEditorViewModel(Hub7Config config)
        {
            this.config = config ?? new Hub7Config();
            Modes = new ObservableCollection<Mode>(
                this.config.Modes != null
                    ? this.config.Modes
                    : new System.Collections.Generic.List<Mode>());
            if (Modes.Count > 0)
            {
                SelectedMode = Modes[0];
            }
            AddModeCommand = new RelayCommand(_ => AddMode());
            RemoveModeCommand = new RelayCommand(_ => RemoveMode(), _ => SelectedMode != null);
        }

        public ObservableCollection<Mode> Modes { get; private set; }

        public Mode SelectedMode
        {
            get { return selectedMode; }
            set
            {
                if (SetProperty(ref selectedMode, value))
                {
                    OnPropertyChanged("ModeName");
                    OnPropertyChanged("Hotkey");
                    OnPropertyChanged("AccentColor");
                }
            }
        }

        public string ModeName
        {
            get { return selectedMode != null ? selectedMode.Name : string.Empty; }
            set
            {
                if (selectedMode != null && selectedMode.Name != value)
                {
                    selectedMode.Name = value;
                    OnPropertyChanged("ModeName");
                }
            }
        }

        public string Hotkey
        {
            get { return selectedMode != null ? selectedMode.Hotkey : string.Empty; }
            set
            {
                if (selectedMode != null && selectedMode.Hotkey != value)
                {
                    selectedMode.Hotkey = value;
                    OnPropertyChanged("Hotkey");
                }
            }
        }

        public string AccentColor
        {
            get { return selectedMode != null ? selectedMode.AccentColor : "#007ACC"; }
            set
            {
                if (selectedMode != null && selectedMode.AccentColor != value)
                {
                    selectedMode.AccentColor = value;
                    OnPropertyChanged("AccentColor");
                }
            }
        }

        public ICommand AddModeCommand { get; private set; }
        public ICommand RemoveModeCommand { get; private set; }

        private void AddMode()
        {
            Mode mode = new Mode
            {
                Id = "mode-" + Guid.NewGuid().ToString("N"),
                Name = "Новый режим",
                Hotkey = "Ctrl+Alt+1",
                AccentColor = "#007ACC"
            };
            Modes.Add(mode);
            SelectedMode = mode;
        }

        private void RemoveMode()
        {
            if (SelectedMode != null)
            {
                Modes.Remove(SelectedMode);
                SelectedMode = Modes.Count > 0 ? Modes[0] : null;
            }
        }

        public void ApplyToConfig()
        {
            config.Modes = new System.Collections.Generic.List<Mode>(Modes);
        }
    }
}
