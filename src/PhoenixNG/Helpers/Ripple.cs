using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace PhoenixNG.Helpers;

public static class Ripple
{
    public static readonly DependencyProperty EnabledProperty =
        DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(Ripple),
            new PropertyMetadata(false, OnEnabled));
    public static bool GetEnabled(DependencyObject d) => (bool)d.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject d, bool v) => d.SetValue(EnabledProperty, v);

    public static readonly DependencyProperty BrushProperty =
        DependencyProperty.RegisterAttached("Brush", typeof(Brush), typeof(Ripple),
            new PropertyMetadata(new SolidColorBrush(Color.FromArgb(0x4D, 0x00, 0x7A, 0xFF))));
    public static Brush GetBrush(DependencyObject d) => (Brush)d.GetValue(BrushProperty);
    public static void SetBrush(DependencyObject d, Brush v) => d.SetValue(BrushProperty, v);

    static void OnEnabled(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Button b)
        {
            if ((bool)e.NewValue) b.PreviewMouseLeftButtonDown += OnDown;
            else b.PreviewMouseLeftButtonDown -= OnDown;
        }
    }

    static void OnDown(object sender, RoutedEventArgs e)
    {
        try
        {
            var b = (Button)sender;
            var canvas = b.Template?.FindName("RipCanvas", b) as Canvas;
            if (canvas == null || canvas.ActualWidth < 5) return;
            var pt = Mouse.GetPosition(canvas);
            double max = Math.Max(canvas.ActualWidth, canvas.ActualHeight) * 2.2;
            var el = new Ellipse { Width = 12, Height = 12, Fill = GetBrush(b), IsHitTestVisible = false, Opacity = 0.9 };
            Canvas.SetLeft(el, pt.X - 6);
            Canvas.SetTop(el, pt.Y - 6);
            canvas.Children.Add(el);
            canvas.Clip = new RectangleGeometry(new Rect(0, 0, canvas.ActualWidth, canvas.ActualHeight), 12, 12);
            var dur = TimeSpan.FromMilliseconds(450);
            var sb = new Storyboard();
            var dw = new DoubleAnimation(12, max, dur);
            var dh = new DoubleAnimation(12, max, dur);
            var dx = new DoubleAnimation(pt.X - 6, pt.X - max / 2, dur);
            var dy = new DoubleAnimation(pt.Y - 6, pt.Y - max / 2, dur);
            var op = new DoubleAnimation(0.9, 0, dur);
            Storyboard.SetTarget(dw, el); Storyboard.SetTargetProperty(dw, new PropertyPath(Ellipse.WidthProperty));
            Storyboard.SetTarget(dh, el); Storyboard.SetTargetProperty(dh, new PropertyPath(Ellipse.HeightProperty));
            Storyboard.SetTarget(dx, el); Storyboard.SetTargetProperty(dx, new PropertyPath("(Canvas.Left)"));
            Storyboard.SetTarget(dy, el); Storyboard.SetTargetProperty(dy, new PropertyPath("(Canvas.Top)"));
            Storyboard.SetTarget(op, el); Storyboard.SetTargetProperty(op, new PropertyPath(Ellipse.OpacityProperty));
            sb.Children.Add(dw); sb.Children.Add(dh); sb.Children.Add(dx); sb.Children.Add(dy); sb.Children.Add(op);
            sb.Completed += (_, _) => { try { canvas.Children.Remove(el); } catch { } };
            sb.Begin();
        }
        catch { }
    }
}
