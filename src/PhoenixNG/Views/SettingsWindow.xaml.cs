using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using PhoenixNG.Core;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class SettingsWindow : ChromeWindow
{
    readonly AppConfig _cfg;

    public SettingsWindow(AppConfig cfg)
    {
        InitializeComponent();
        _cfg = cfg;
        CmbLang.ItemsSource = new[] { "English", "فارسی" };
        CmbLang.SelectedIndex = cfg.Language == "fa" ? 1 : 0;
        CmbTheme.ItemsSource = new[] { "Light", "Dark" };
        CmbTheme.SelectedIndex = cfg.Theme == "dark" ? 1 : 0;
        ChkAutoStart.IsChecked = cfg.AutoStart;
        ChkTray.IsChecked = cfg.MinimizeToTray;
        ChkLan.IsChecked = cfg.AllowLan;
        CmbLogLevel.ItemsSource = new[] { "warning", "info", "debug", "error" };
        CmbLogLevel.SelectedItem = cfg.LogLevel;
        TxtMixed.Text = cfg.MixedPort.ToString();
        TxtSocks.Text = cfg.SocksPort.ToString();
        TxtHttp.Text = cfg.HttpPort.ToString();
        ChkSniff.IsChecked = cfg.Sniffing;
        ChkMux.IsChecked = cfg.Mux;
        ChkTun2.IsChecked = cfg.TunEnabled;
        CmbStack.ItemsSource = new[] { "system", "gvisor", "mixed" };
        CmbStack.SelectedItem = cfg.TunStack;
        TxtMtu.Text = cfg.TunMtu.ToString();
        TxtDns.Text = cfg.DnsServers;
        ChkHijack.IsChecked = cfg.DnsHijack;
        ChkFake.IsChecked = cfg.FakeDns;
        CmbCore.ItemsSource = new[] { "Xray", "sing-box", "mihomo" };
        CmbCore.SelectedIndex = (int)cfg.CoreType;
        TxtCorePath.Text = cfg.CorePath;
        Title = Lang.G("title_set");
        TabGen.Header = Lang.G("tab_gen");
        TabPorts.Header = Lang.G("tab_ports");
        TabTun.Header = Lang.G("tab_tun");
        TabDns.Header = Lang.G("tab_dns");
        TabCore.Header = Lang.G("tab_core");
        TabHot.Header = Lang.G("tab_hot");
        BtnOK.Content = Lang.G("ok");
        BtnCancel.Content = Lang.G("cancel");
    }

    void BtnBrowse_Click(object sender, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Filter = "Executable|*.exe|All|*.*" };
        if (d.ShowDialog() == true) TxtCorePath.Text = d.FileName;
    }

    async void BtnDownload_Click(object sender, RoutedEventArgs e)
    {
        var core = (CoreType)CmbCore.SelectedIndex;
        BtnDownload.IsEnabled = false;
        try
        {
            var p = new Progress<string>(s => TxtDlLog.AppendText(s + Environment.NewLine));
            string path = await Task.Run(() => CoreDownloader.DownloadAsync(core, p));
            TxtDlLog.AppendText("OK: " + path + Environment.NewLine);
        }
        catch (Exception ex)
        {
            TxtDlLog.AppendText("FAILED: " + ex.Message + Environment.NewLine);
        }
        BtnDownload.IsEnabled = true;
    }

    public void SelectCore()
    {
        try { TabCore.IsSelected = true; } catch { }
    }

    static int IntOr(string s, int d) => int.TryParse(s.Trim(), out int v) ? v : d;

    void BtnOK_Click(object sender, RoutedEventArgs e)
    {
        _cfg.Language = CmbLang.SelectedIndex == 1 ? "fa" : "en";
        _cfg.Theme = CmbTheme.SelectedIndex == 1 ? "dark" : "light";
        bool auto = ChkAutoStart.IsChecked == true;
        if (auto != _cfg.AutoStart) ApplyAutoStart(auto);
        _cfg.AutoStart = auto;
        _cfg.MinimizeToTray = ChkTray.IsChecked == true;
        _cfg.AllowLan = ChkLan.IsChecked == true;
        _cfg.LogLevel = (CmbLogLevel.SelectedItem as string) ?? "warning";
        _cfg.MixedPort = IntOr(TxtMixed.Text, _cfg.MixedPort);
        _cfg.SocksPort = IntOr(TxtSocks.Text, _cfg.SocksPort);
        _cfg.HttpPort = IntOr(TxtHttp.Text, _cfg.HttpPort);
        _cfg.Sniffing = ChkSniff.IsChecked == true;
        _cfg.Mux = ChkMux.IsChecked == true;
        _cfg.TunEnabled = ChkTun2.IsChecked == true;
        _cfg.TunStack = (CmbStack.SelectedItem as string) ?? "system";
        _cfg.TunMtu = IntOr(TxtMtu.Text, 9000);
        _cfg.DnsServers = TxtDns.Text.Trim();
        _cfg.DnsHijack = ChkHijack.IsChecked == true;
        _cfg.FakeDns = ChkFake.IsChecked == true;
        _cfg.CoreType = (CoreType)CmbCore.SelectedIndex;
        _cfg.CorePath = TxtCorePath.Text.Trim();
        Lang.Cur = _cfg.Language;
        DialogResult = true;
    }

    static void ApplyAutoStart(bool on)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) return;
            if (on)
            {
                string exe = Environment.ProcessPath ?? "";
                if (exe != "") key.SetValue("PhoenixNG", "\"" + exe + "\"");
            }
            else key.DeleteValue("PhoenixNG", false);
        }
        catch (Exception ex)
        {
            MessageDialog.Show("Auto-start failed: " + ex.Message, "PhoenixNG");
        }
    }
}
