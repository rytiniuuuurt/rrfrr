using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Hub7.UI.Behaviors
{
    public static class RippleBehavior
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(RippleBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(DependencyObject element, bool value)
        {
            element.SetValue(IsEnabledProperty, value);
        }

        public static bool GetIsEnabled(DependencyObject element)
        {
            return (bool)element.GetValue(IsEnabledProperty);
        }

        private static void OnIsEnabledChanged(
            DependencyObject dependencyObject,
            DependencyPropertyChangedEventArgs e)
        {
            Button button = dependencyObject as Button;
            if (button == null)
            {
                return;
            }

            if ((bool)e.NewValue)
            {
                button.Loaded -= ButtonLoaded;
                button.Loaded += ButtonLoaded;
                button.IsEnabledChanged -= ButtonIsEnabledChanged;
                button.IsEnabledChanged += ButtonIsEnabledChanged;
                Hook(button);
            }
            else
            {
                button.Loaded -= ButtonLoaded;
                button.IsEnabledChanged -= ButtonIsEnabledChanged;
                button.PreviewMouseLeftButtonDown -= ButtonPreviewMouseLeftButtonDown;
            }
        }

        private static void ButtonLoaded(object sender, RoutedEventArgs e)
        {
            Hook(sender as Button);
        }

        private static void Hook(Button button)
        {
            if (button == null)
            {
                return;
            }
            button.PreviewMouseLeftButtonDown -= ButtonPreviewMouseLeftButtonDown;
            button.PreviewMouseLeftButtonDown += ButtonPreviewMouseLeftButtonDown;
        }

        private static void ButtonIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null)
            {
                return;
            }
            if (!button.IsEnabled)
            {
                button.PreviewMouseLeftButtonDown -= ButtonPreviewMouseLeftButtonDown;
            }
            else
            {
                Hook(button);
            }
        }

        private static void ButtonPreviewMouseLeftButtonDown(
            object sender, MouseButtonEventArgs e)
        {
            Button button = sender as Button;
            if (button == null || !button.IsEnabled)
            {
                return;
            }

            button.ApplyTemplate();
            Canvas canvas = button.Template != null
                ? button.Template.FindName("RippleCanvas", button) as Canvas
                : null;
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
            canvas.Children.Add(ripple);

            double target = Math.Max(button.ActualWidth, button.ActualHeight) * 1.8;
            Duration duration = new Duration(TimeSpan.FromMilliseconds(150));
            DoubleAnimation leftAnimation =
                new DoubleAnimation(point.X - target / 2, duration);
            DoubleAnimation topAnimation =
                new DoubleAnimation(point.Y - target / 2, duration);
            DoubleAnimation widthAnimation =
                new DoubleAnimation(target, duration);
            DoubleAnimation heightAnimation =
                new DoubleAnimation(target, duration);
            DoubleAnimation opacityAnimation =
                new DoubleAnimation(0.55, 0, duration);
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
    }
}
