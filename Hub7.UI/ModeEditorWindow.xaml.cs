using System;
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

        private void CancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
