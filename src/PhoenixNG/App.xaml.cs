using System;
using System.Linq;
using System.Windows;
using PhoenixNG.Core;

namespace PhoenixNG;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Any(a => a == "--smoke"))
        {
            int fails = 0;
            try { fails = PhoenixNG.Helpers.Smoke.Run(); }
            catch (Exception ex) { try { Console.WriteLine("SMOKE FATAL: " + ex); } catch { } fails = 99; }
            Shutdown(Math.Min(fails, 100));
            return;
        }
        try
        {
            var cfg = Store.Load();
            Logger.SetLevel(cfg.LogLevel);
            Logger.Info("PhoenixNG starting...");
        }
        catch { }
        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                Logger.Error("Unhandled: " + args.Exception.ToString());
                string msg = args.Exception.Message;
                var inner = args.Exception.InnerException;
                while (inner != null) { msg += "\n\u2192 " + inner.Message; inner = inner.InnerException; }
                MessageBox.Show(msg, "PhoenixNG", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
            args.Handled = true;
        };
    }
}
