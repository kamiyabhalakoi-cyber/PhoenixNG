using System;
using System.Windows;
using PhoenixNG.Core;

namespace PhoenixNG;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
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
