using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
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
            AttachRippleHandlers(this);
            ThicknessAnimation ambientAnimation = new ThicknessAnimation(
                new Thickness(-120, -120, 0, 0),
                new Thickness(-40, 30, 0, 0),
                new Duration(TimeSpan.FromSeconds(20)));
            ambientAnimation.AutoReverse = true;
            ambientAnimation.RepeatBehavior = RepeatBehavior.Forever;
            AmbientOne.BeginAnimation(MarginProperty, ambientAnimation);
        }

        private void AttachRippleHandlers(DependencyObject parent)
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                Button button = child as Button;
                if (button != null)
                {
                    button.PreviewMouseLeftButtonDown -= ButtonPreviewMouseLeftButtonDown;
                    button.PreviewMouseLeftButtonDown += ButtonPreviewMouseLeftButtonDown;
                }
                AttachRippleHandlers(child);
            }
        }

        private void ButtonPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Button button = sender as Button;
            if (button == null || !button.IsEnabled)
            {
                return;
            }

            Canvas canvas = FindVisualChild<Canvas>(button, "RippleCanvas");
            if (canvas == null)
            {
                return;
            }

            Point point = e.GetPosition(button);
            Ellipse ripple = new Ellipse
            {
                Width = 0,
                Height = 0,
                Fill = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(ripple, point.X);
            Canvas.SetTop(ripple, point.Y);
            canvas.Children.Add(ripple);

            double target = Math.Max(button.ActualWidth, button.ActualHeight) * 1.8;
            Duration duration = new Duration(TimeSpan.FromMilliseconds(150));
            DoubleAnimation widthAnimation = new DoubleAnimation(0, target, duration);
            DoubleAnimation heightAnimation = new DoubleAnimation(0, target, duration);
            DoubleAnimation leftAnimation = new DoubleAnimation(point.X, point.X - target / 2, duration);
            DoubleAnimation topAnimation = new DoubleAnimation(point.Y, point.Y - target / 2, duration);
            DoubleAnimation opacityAnimation = new DoubleAnimation(0.55, 0, duration);
            leftAnimation.Completed += delegate
            {
                canvas.Children.Remove(ripple);
            };
            ripple.BeginAnimation(Canvas.LeftProperty, leftAnimation);
            ripple.BeginAnimation(Canvas.TopProperty, topAnimation);
            ripple.BeginAnimation(FrameworkElement.WidthProperty, widthAnimation);
            ripple.BeginAnimation(FrameworkElement.HeightProperty, heightAnimation);
            ripple.BeginAnimation(UIElement.OpacityProperty, opacityAnimation);
        }

        private static T FindVisualChild<T>(DependencyObject parent, string name) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                T typedChild = child as T;
                if (typedChild != null)
                {
                    FrameworkElement element = typedChild as FrameworkElement;
                    if (element != null && element.Name == name)
                    {
                        return typedChild;
                    }
                }
                T result = FindVisualChild<T>(child, name);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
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
