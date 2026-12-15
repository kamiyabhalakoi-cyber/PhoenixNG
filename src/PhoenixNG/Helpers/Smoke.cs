using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PhoenixNG.Core;
using PhoenixNG.Views;

namespace PhoenixNG.Helpers;

/// <summary>Self test: builds every window on a real Windows machine,
/// renders each to PNG and logs PASS/FAIL. Run: PhoenixNG.exe --smoke</summary>
public static class Smoke
{
    static string _dir = "";

    public static int Run()
    {
        _dir = Path.Combine(AppContext.BaseDirectory, "smoke-out");
        Directory.CreateDirectory(_dir);
        foreach (var f in Directory.GetFiles(_dir)) Try(() => File.Delete(f));
        int fails = 0;
        var cfg = Store.Load();
        var sample = new ServerItem
        {
            Type = "VLESS", Address = "example.com", Port = 443, Remarks = "demo",
            IdOrUser = Guid.NewGuid().ToString(), Transport = "tcp", Tls = "tls", SubGroup = "Manual"
        };

        Step("01-main-dark", "dark", () => new MainWindow(), ref fails);
        Step("02-main-light-rows", "light", () => { var w = new MainWindow(); w.SmokeSeed(); return w; }, ref fails);
        Step("03-add-new", "dark", () => new AddServerWindow(null), ref fails);
        Step("04-add-edit", "dark", () => new AddServerWindow(sample), ref fails);
        Step("05-settings", "dark", () => new SettingsWindow(cfg), ref fails);
        Step("06-subs", "dark", () => new SubscriptionWindow(cfg), ref fails);
        Step("07-routing", "dark", () => new RoutingWindow(cfg), ref fails);
        Step("08-share", "dark", () => new ShareWindow(sample), ref fails);
        Step("09-commands", "dark", () => new CommandWindow(new List<(string label, string code)>
        {
            ("Add server", "add"),
            ("demo \u00B7 example.com", "srv:smoke1")
        }), ref fails);
        Step("10-dlg-ok", "dark", () => new MessageDialog("Smoke message body. This is the second line of text.", "PhoenixNG", MessageBoxButton.OK, MessageBoxImage.Information), ref fails);
        Step("11-dlg-yesno", "dark", () => new MessageDialog("Do you want to proceed with this action?", "PhoenixNG", MessageBoxButton.YesNo, MessageBoxImage.Question), ref fails);
        Step("12-dlg-error", "light", () => new MessageDialog("Something failed: Core exited immediately.", "PhoenixNG", MessageBoxButton.OK, MessageBoxImage.Error), ref fails);

        Say("SMOKE DONE fails=" + fails);
        return fails;
    }

    static void Step(string name, string theme, Func<Window> make, ref int fails)
    {
        try
        {
            Window w = make();
            Theme.Apply(theme);
            Pump();
            Try(() => w.UpdateLayout());
            Pump();
            try
            {
                w.WindowStartupLocation = WindowStartupLocation.Manual;
                w.Left = -20000;
                w.Top = 0;
                w.ShowActivated = false;
                try { w.Show(); } catch (Exception ex) { Say(name + " show-fallback: " + OneLine(ex)); }
                Pump();
                Try(() => w.UpdateLayout());
                Pump();
                Shot(w, Path.Combine(_dir, name + ".png"));
                Say("PASS " + name);
            }
            finally
            {
                Try(() => w.Close());
                Try(() => { if (w.IsVisible) w.Hide(); });
            }
            Pump();
        }
        catch (Exception ex) { fails++; Say("FAIL " + name + " :: " + OneLine(ex)); }
    }

    static void Shot(Window w, string path)
    {
        FrameworkElement root = ShotRoot(w);
        double W = w.Width;
        if (double.IsNaN(W) || W < 50) W = 800;
        double H = w.Height;
        if (double.IsNaN(H) || H < 50 || w.SizeToContent is SizeToContent.Height or SizeToContent.WidthAndHeight)
        {
            root.Measure(new Size(W, 2000));
            H = Math.Max(100, root.DesiredSize.Height);
        }
        root.Measure(new Size(W, H));
        root.Arrange(new Rect(0, 0, W, H));
        root.UpdateLayout();
        int pw = Math.Max(1, (int)Math.Round(W));
        int ph = Math.Max(1, (int)Math.Round(H));
        var bmp = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(root);
        using var fs = File.OpenWrite(path);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        enc.Save(fs);
    }

    static FrameworkElement ShotRoot(Window w)
    {
        try
        {
            if (VisualTreeHelper.GetChildrenCount(w) > 0 &&
                VisualTreeHelper.GetChild(w, 0) is FrameworkElement fe &&
                fe.ActualWidth > 10 && fe.ActualHeight > 10)
                return fe;
        }
        catch { }
        return (FrameworkElement)w.Content;
    }

    static void Say(string s)
    {
        try { Console.WriteLine(s); } catch { }
        try { File.AppendAllText(Path.Combine(_dir, "smoke.log"), DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); } catch { }
    }

    static void Try(Action a) { try { a(); } catch { } }

    static string OneLine(Exception ex)
    {
        string s = ex.GetType().Name + ": " + ex.Message;
        var i = ex.InnerException;
        int n = 0;
        while (i != null && n++ < 3) { s += " -> " + i.GetType().Name + ": " + i.Message; i = i.InnerException; }
        return s.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    static void Pump()
    {
        try { Dispatcher.CurrentDispatcher.Invoke(new Action(() => { }), DispatcherPriority.Background); } catch { }
    }
}
