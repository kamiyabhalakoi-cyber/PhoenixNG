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
            try { Logger.Error("Unhandled: " + args.Exception.Message); } catch { }
            MessageBox.Show(args.Exception.Message, "PhoenixNG", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}
