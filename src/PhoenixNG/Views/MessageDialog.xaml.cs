using System.Windows;
using System.Windows.Input;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class MessageDialog : Window
{
    readonly MessageBoxResult _a;
    readonly MessageBoxResult _b;

    internal MessageDialog(string text, string caption, MessageBoxButton buttons, MessageBoxImage icon)
    {
        InitializeComponent();
        Title = caption;
        FlowDirection = Lang.Cur == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Txt.Text = text;
        Ico.Text = icon switch
        {
            MessageBoxImage.Error or MessageBoxImage.Hand or MessageBoxImage.Stop => "\u26D4",
            MessageBoxImage.Warning or MessageBoxImage.Exclamation => "\u26A0\uFE0F",
            MessageBoxImage.Question => "\u2753",
            _ => "\u24D8"
        };
        if (buttons == MessageBoxButton.YesNo)
        {
            BtnA.Content = Lang.G("yes"); _a = MessageBoxResult.Yes;
            BtnB.Content = Lang.G("no"); _b = MessageBoxResult.No;
            BtnB.Visibility = Visibility.Visible;
        }
        else if (buttons == MessageBoxButton.OKCancel)
        {
            BtnA.Content = Lang.G("ok"); _a = MessageBoxResult.OK;
            BtnB.Content = Lang.G("cancel"); _b = MessageBoxResult.Cancel;
            BtnB.Visibility = Visibility.Visible;
        }
        else
        {
            BtnA.Content = Lang.G("ok"); _a = MessageBoxResult.OK;
        }
        BtnA.Focus();
    }

    public static MessageBoxResult Show(string text, string caption = "PhoenixNG",
        MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage icon = MessageBoxImage.Information)
    {
        try
        {
            var w = new MessageDialog(text, caption, buttons, icon);
            try
            {
                var main = Application.Current?.MainWindow;
                if (main != null && main != w && main.IsVisible) w.Owner = main;
            }
            catch { }
            return w.ShowDialog() == true ? w._a : w._b;
        }
        catch
        {
            return MessageBox.Show(text, caption, buttons, icon);
        }
    }

    void BtnA_Click(object sender, RoutedEventArgs e)
    {
        try { DialogResult = true; } catch { try { Close(); } catch { } }
    }

    void BtnB_Click(object sender, RoutedEventArgs e)
    {
        try { DialogResult = false; } catch { try { Close(); } catch { } }
    }

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        try
        {
            if (e.Key == Key.Enter) { DialogResult = true; e.Handled = true; }
            else if (e.Key == Key.Escape)
            {
                DialogResult = BtnB.Visibility == Visibility.Visible ? (bool?)false : true;
                e.Handled = true;
            }
        }
        catch { }
    }

    void Zone_Drag(object sender, MouseButtonEventArgs e)
    {
        try { if (e.Source == sender && e.LeftButton == MouseButtonState.Pressed) DragMove(); }
        catch { }
    }
}
