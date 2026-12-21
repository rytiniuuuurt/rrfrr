using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using Hub7.Core.Abstractions;
using Hub7.Core.Models;
using Hub7.Core.Services;
using Hub7.UI.ViewModels;

namespace Hub7.UI
{
    public partial class ModeEditorWindow : Window
    {
        private readonly Hub7Config config;
        private readonly ModeEditorViewModel viewModel;

        public ModeEditorWindow(Hub7Config config)
        {
            InitializeComponent();
            this.config = config ?? new Hub7Config();
            viewModel = new ModeEditorViewModel(this.config);
            DataContext = viewModel;
        }

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            try
            {
                string validationError = Validate();
                if (!string.IsNullOrEmpty(validationError))
                {
                    MessageBox.Show(validationError, "Проверка режимов",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                viewModel.ApplyToConfig();
                ConfigService service = new ConfigService(new NullLogger());
                service.Save(config);
                DialogResult = true;
                Close();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.WriteLine(exception.ToString());
                MessageBox.Show("Не удалось сохранить режимы: " + exception.Message,
                    "Hub7", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string Validate()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> hotkeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Mode mode in viewModel.Modes)
            {
                if (mode == null)
                {
                    continue;
                }
                if (string.IsNullOrWhiteSpace(mode.Id) || !ids.Add(mode.Id))
                {
                    return "Идентификаторы режимов должны быть непустыми и уникальными.";
                }
                if (string.IsNullOrWhiteSpace(mode.Name))
                {
                    return "Название режима не должно быть пустым.";
                }
                if (!string.IsNullOrEmpty(mode.Hotkey) && !hotkeys.Add(mode.Hotkey))
                {
                    return "Хоткеи режимов должны быть уникальными.";
                }
                if (!string.IsNullOrEmpty(mode.AccentColor) &&
                    !Regex.IsMatch(mode.AccentColor, "^#[0-9A-Fa-f]{6}$"))
                {
                    return "Цвет акцента должен иметь формат #RRGGBB.";
                }
            }
            return null;
        }

        private void CancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
