using System;
using System.Windows;

namespace Hub7.UI
{
    public partial class VpnWindow : Window
    {
        public VpnWindow()
        {
            InitializeComponent();
        }

        private void StatusClick(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "Статус: провайдер не подключён к системной службе.";
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
