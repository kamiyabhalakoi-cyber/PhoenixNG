using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PhoenixNG.Views;

/// <summary>Base class for all dialog windows: borderless glass window with
/// custom titlebar (drag to move, X to close). Template lives in App.xaml.</summary>
public class ChromeWindow : Window
{
    public ChromeWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        FontFamily = new FontFamily("Segoe UI");
        SetResourceReference(StyleProperty, typeof(ChromeWindow));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("PART_Close") is Button b)
            b.Click += (_, _) => { try { DialogResult = false; } catch { try { Close(); } catch { } } };
        if (GetTemplateChild("PART_Title") is FrameworkElement t)
            t.MouseLeftButtonDown += (_, e) => { try { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); } catch { } };
    }
}
