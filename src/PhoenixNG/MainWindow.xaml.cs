using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PhoenixNG.Core;
using PhoenixNG.Helpers;
using PhoenixNG.Views;
using WinForms = System.Windows.Forms;

namespace PhoenixNG;

public partial class MainWindow : Window
{
    AppConfig _cfg;
    readonly ObservableCollection<ServerItem> _rows = new();
    readonly List<(string line, string level)> _logBuf = new();
    CoreProcess? _core;
    readonly TrafficService _traffic = new();
    WinForms.NotifyIcon? _tray;
    readonly DispatcherTimer _sessTimer = new();
    readonly DispatcherTimer _chartTimer = new();
    readonly List<double> _chD = new();
    readonly List<double> _chU = new();
    long _sessUp, _sessDown;
    double _rateUp, _rateDown;
    DateTime _sessStart;
    bool _proxyApplied;
    bool _closing;
    bool _loading = true;
    HwndSource? _hs;

    public MainWindow()
    {
        InitializeComponent();
        LoadLogo();
        _cfg = Store.Load();
        Lang.Cur = _cfg.Language == "en" ? "en" : "fa";
        Theme.Apply(_cfg.Theme);
        Theme.Changed += OnThemeChanged;
        Logger.OnLine += UiLog;
        Logger.SetLevel(_cfg.LogLevel);
        Grid.ItemsSource = _rows;
        CmbLogLevel.ItemsSource = new[] { "warning", "info", "debug", "error" };
        CmbLogLevel.SelectedItem = _cfg.LogLevel;
        _traffic.OnTraffic += (up, dn) =>
        {
            _sessUp += up; _sessDown += dn; _rateUp = up; _rateDown = dn;
            Dispatcher.Invoke(() =>
            {
                LblSDnV.Text = ServerItem.Fmt(_sessDown);
                LblSUpV.Text = ServerItem.Fmt(_sessUp);
            });
        };
        _sessTimer.Interval = TimeSpan.FromSeconds(1);
        _sessTimer.Tick += (_, _) =>
        {
            if (_core is { IsRunning: true })
                LblUpV.Text = (DateTime.Now - _sessStart).ToString(@"hh\:mm\:ss");
        };
        _sessTimer.Start();
        _chartTimer.Interval = TimeSpan.FromMilliseconds(700);
        _chartTimer.Tick += (_, _) => PushChart();
        _chartTimer.Start();
        try { BuildTray(); } catch { }
        try
        {
            bool admin = new WindowsPrincipal(WindowsIdentity.GetCurrent())
                .IsInRole(WindowsBuiltInRole.Administrator);
            LblAdmin.Text = admin ? "● Admin" : "Not Admin";
        }
        catch { }
        ChkTun.IsChecked = _cfg.TunEnabled;
        ApplyLanguage();
        _loading = false;
        UpdateStatus();
        Logger.Info("Ready. " + _cfg.Servers.Count + " servers loaded.");
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        try
        {
            _hs = (HwndSource)PresentationSource.FromVisual(this);
            _hs.AddHook(WndProc);
            Hotkey.Register(_hs, 1, ModifierKeys.Control | ModifierKeys.Shift, Key.P);
            Hotkey.Register(_hs, 2, ModifierKeys.Control | ModifierKeys.Shift, Key.S);
            Hotkey.Register(_hs, 3, ModifierKeys.Control | ModifierKeys.Shift, Key.T);
        }
        catch { }
    }

    IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x0312)
        {
            int id = w.ToInt32();
            if (id == 1) { if (IsVisible) Hide(); else ShowMe(); }
            else if (id == 2) ToggleProxyQuick();
            else if (id == 3) ChkTun.IsChecked = ChkTun.IsChecked != true;
            handled = true;
        }
        return IntPtr.Zero;
    }

    void ToggleProxyQuick()
    {
        if (_core is not { IsRunning: true }) return;
        try
        {
            if (_proxyApplied) { SystemProxy.Clear(); _proxyApplied = false; Logger.Warn("System proxy cleared (hotkey)."); }
            else { SystemProxy.SetProxy("127.0.0.1", _cfg.HttpPort); _proxyApplied = true; Logger.Info("System proxy set (hotkey)."); }
        }
        catch (Exception ex) { Logger.Error(ex.Message); }
    }

    ServerItem? Sel => Grid.SelectedItem as ServerItem;
    void Msg(string s) => MessageDialog.Show(s);

    void RefreshGroups()
    {
        var groups = new List<string> { Lang.G("all") };
        groups.AddRange(_cfg.Servers.Select(s => s.SubGroup).Distinct());
        int idx = CmbGroup.SelectedIndex;
        CmbGroup.ItemsSource = groups;
        CmbGroup.SelectedIndex = idx >= 0 && idx < groups.Count ? idx : 0;
    }

    void RefreshGrid()
    {
        string f = (TxtFilter.Text ?? "").ToLowerInvariant();
        string g = CmbGroup.SelectedItem as string ?? "";
        _rows.Clear();
        int n = 0;
        foreach (var s in _cfg.Servers)
        {
            if (f != "" && !(s.Remarks + " " + s.Address + " " + s.Type).ToLowerInvariant().Contains(f)) continue;
            if (g != "" && g != Lang.G("all") && s.SubGroup != g) continue;
            _rows.Add(s);
            n++;
        }
        LblCount.Text = n + " " + Lang.G("servers");
        EmptyHint.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
        var act = _rows.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
        if (act != null) Grid.SelectedItem = act;
    }

    void ApplyLanguage()
    {
        FlowDirection = Lang.Cur == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        BtnLang.Content = Lang.Cur == "fa" ? "EN" : "فارسی";
        BtnTheme.Content = _cfg.Theme == "dark" ? "☀" : "☾";
        BtnSubs.Content = "📦 " + Lang.G("subs");
        BtnRouting.Content = "⑂ " + Lang.G("routing");
        BtnSettings.Content = "⚙ " + Lang.G("settings");
        BtnHelp.Content = "ⓘ " + Lang.G("help");
        BtnReload.Content = "⟳ " + Lang.G("reload");
        BtnAdd.Content = "＋ " + Lang.G("add");
        BtnPing.Content = "⇹ " + Lang.G("ping");
        BtnSpeed.Content = "⚡ " + Lang.G("speed");
        BtnBest.Content = "★ " + Lang.G("best");
        BtnStats.Content = "▦ " + Lang.G("stats");
        LblUpK.Text = Lang.G("uptime");
        LblSDnK.Text = Lang.G("down") + " · " + Lang.G("session");
        LblSUpK.Text = Lang.G("up") + " · " + Lang.G("session");
        string[] heads = { Lang.G("type"), Lang.G("remarks"), Lang.G("address"), Lang.G("port"), Lang.G("transport"), Lang.G("tls"), Lang.G("sub"), Lang.G("delay"), Lang.G("speed"), Lang.G("tup"), Lang.G("tdown") };
        for (int i = 0; i < heads.Length && i < Grid.Columns.Count; i++)
            Grid.Columns[i].Header = heads[i];
        var cm = (System.Windows.Controls.ContextMenu)Grid.ContextMenu;
        string[] ctx = { Lang.G("add"), Lang.G("import"), Lang.G("export"), Lang.G("setactive"), Lang.G("remove"), Lang.G("ping"), Lang.G("speed"), Lang.G("qr"), Lang.G("export") };
        int[] idx = { 0, 1, 2, 3, 4, 6, 7, 8, 9 };
        for (int k = 0; k < idx.Length; k++)
            ((MenuItem)cm.Items[idx[k]]).Header = ctx[k];
        EmptyHint.Text = "\U0001F4ED  " + Lang.G("emptyhint");
        BtnClearLog.Content = Lang.G("clear");
        ChkAutoRef.Content = Lang.G("autoref");
        ChkAutoScroll.Content = Lang.G("autosc");
        LblProxy.Text = Lang.G("proxy");
        LblRoute.Text = Lang.G("route");
        CmbProxy.ItemsSource = new[] { Lang.G("px_clear"), Lang.G("px_auto"), Lang.G("px_pac"), Lang.G("px_keep") };
        CmbProxy.SelectedIndex = (int)_cfg.ProxyMode;
        CmbRoute.ItemsSource = new[] { Lang.G("rt_global"), Lang.G("rt_white"), Lang.G("rt_black"), Lang.G("rt_custom") };
        CmbRoute.SelectedIndex = (int)_cfg.RouteMode;
        RefreshGroups();
        RefreshGrid();
        UpdateStatus();
    }

    void UpdateStatus()
    {
        var act = _cfg.Servers.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
        bool running = _core is { IsRunning: true };
        if (act != null && running)
        {
            TxtStatus.Text = "● " + act.Remarks + " · " + act.DelayText;
            TxtStatus.Foreground = (Brush)FindResource("Good");
        }
        else
        {
            TxtStatus.Text = Lang.G("noactive");
            TxtStatus.Foreground = (Brush)FindResource("Bad");
        }
        TxtLocal.Text = "Local mixed:" + _cfg.MixedPort;
    }

    void UiLog(LogLine l)
    {
        if (l.Level is "info" or "debug" && ChkAutoRef != null && ChkAutoRef.IsChecked == false) return;
        string line = $"[{l.Time:HH:mm:ss}] [{l.Level}] {l.Message}";
        lock (_logBuf)
        {
            _logBuf.Add((line, l.Level));
            if (_logBuf.Count > 2000) _logBuf.RemoveRange(0, 500);
        }
        Dispatcher.Invoke(() =>
        {
            string f = (TxtLogFilter.Text ?? "").ToLowerInvariant();
            if (f == "" || line.ToLowerInvariant().Contains(f))
            {
                                var p = new Paragraph(new Run(line)) { Margin = new Thickness(0) };
                p.Foreground = LogColor(l);
                TxtLog.Document.Blocks.Add(p);
                if (ChkAutoScroll.IsChecked != false) TxtLog.ScrollToEnd();
                while (TxtLog.Document.Blocks.Count > 2000)
                    TxtLog.Document.Blocks.Remove(TxtLog.Document.Blocks.FirstBlock);
            }
        });
    }

    async Task ActivateAsync(ServerItem s)
    {
        try
        {
            TxtStatus.Text = "…";
            _core?.Dispose();
            _traffic.Stop();
            _core = new CoreProcess(_cfg.CoreType,
                string.IsNullOrWhiteSpace(_cfg.CorePath) ? null : _cfg.CorePath);
            string config = _cfg.CoreType switch
            {
                CoreType.Xray => XrayConfig.Generate(s, _cfg),
                CoreType.SingBox => SingBoxConfig.GenerateFull(s, _cfg),
                _ => MihomoConfig.Generate(s, _cfg)
            };
            _core.WriteConfig(config);
            _core.OnLog += line => Logger.Info("[core] " + line);
            await Task.Run(() => _core.Start());
            await Task.Delay(600);
            if (!_core.IsRunning) throw new Exception("Core exited immediately. Check the log.");
            _cfg.ActiveServerId = s.Id;
            Store.Save(_cfg);
            ApplyProxy();
            _sessStart = DateTime.Now;
            _sessUp = _sessDown = 0;
            _chD.Clear(); _chU.Clear();
            if (_cfg.CoreType != CoreType.Xray) _traffic.Start();
            RefreshGrid();
            UpdateStatus();
            Logger.Info(Lang.G("connected") + s.Remarks);
        }
        catch (FileNotFoundException ex)
        {
            Logger.Error(ex.Message);
            var r = MessageDialog.Show(Lang.G("coremissing") + "\n\nOpen Settings > Core to download it now?",
                "PhoenixNG", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r == MessageBoxResult.Yes)
            {
                var w = new SettingsWindow(_cfg) { Owner = this };
                w.SelectCore();
                w.ShowDialog();
            }
            UpdateStatus();
        }
        catch (Exception ex)
        {
            Logger.Error("Activate failed: " + ex.Message);
            Msg(ex.Message);
            UpdateStatus();
        }
    }

    void Disconnect(bool silent = false)
    {
        try { _core?.Stop(); } catch { }
        _traffic.Stop();
        if (_proxyApplied) { try { SystemProxy.Clear(); } catch { } _proxyApplied = false; }
        _cfg.ActiveServerId = "";
        Store.Save(_cfg);
        RefreshGrid();
        UpdateStatus();
        if (!silent) Logger.Warn(Lang.G("disconnected"));
    }

    void ApplyProxy()
    {
        try
        {
            switch (_cfg.ProxyMode)
            {
                case ProxyMode.Auto:
                    SystemProxy.SetProxy("127.0.0.1", _cfg.HttpPort);
                    _proxyApplied = true;
                    break;
                case ProxyMode.Pac:
                    string pac = Path.Combine(Store.DataDir, "proxy.pac");
                    File.WriteAllText(pac, "function FindProxyForURL(u,h){return \"PROXY 127.0.0.1:" + _cfg.HttpPort + "\";}");
                    SystemProxy.SetPac(new Uri(pac).AbsoluteUri);
                    _proxyApplied = true;
                    break;
                case ProxyMode.Clear:
                    SystemProxy.Clear();
                    _proxyApplied = false;
                    break;
                case ProxyMode.Keep:
                    break;
            }
            Logger.Info("Proxy mode applied: " + _cfg.ProxyMode);
        }
        catch (Exception ex) { Logger.Error("Proxy apply failed: " + ex.Message); }
    }

    void PushChart()
    {
        if (_core is { IsRunning: true } && _cfg.CoreType != CoreType.Xray)
        {
            _chD.Add(_rateDown / 1048576.0);
            _chU.Add(_rateUp / 1048576.0);
            _rateUp = _rateDown = 0;
        }
        else { _chD.Add(0); _chU.Add(0); }
        while (_chD.Count > 90) { _chD.RemoveAt(0); _chU.RemoveAt(0); }
        DrawLine(PlDown, _chD);
        DrawLine(PlUp, _chU);
    }

    void DrawLine(System.Windows.Shapes.Polyline pl, List<double> a)
    {
        double w = Chart.ActualWidth, h = Chart.ActualHeight;
        if (w < 10 || h < 10 || a.Count < 2) return;
        double mx = a.Max();
        if (mx < 0.1) mx = 0.1;
        var pts = new PointCollection();
        for (int i = 0; i < a.Count; i++)
            pts.Add(new Point(i / (double)(a.Count - 1) * w, h - 3 - (a[i] / mx) * (h - 6)));
        pl.Points = pts;
    }

    void BuildTray()
    {
        _tray = new WinForms.NotifyIcon
        {
            Text = "PhoenixNG",
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true
        };
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Show / Hide", null, (_, _) => { if (IsVisible) Hide(); else ShowMe(); });
        menu.Items.Add("Disconnect", null, (_, _) => Dispatcher.Invoke(() => Disconnect()));
        menu.Items.Add("Exit", null, (_, _) => Dispatcher.Invoke(() => { _closing = true; Close(); }));
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowMe);
    }

    void ShowMe()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    void BtnMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void BtnMax_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    void Window_StateChanged(object sender, EventArgs e)
    {
        bool max = WindowState == WindowState.Maximized;
        RootBorder.CornerRadius = new CornerRadius(max ? 0 : 18);
        BtnMax.Content = max ? "\u2750" : "\u25A2";
        if (max)
        {
            MaxWidth = SystemParameters.WorkArea.Width;
            MaxHeight = SystemParameters.WorkArea.Height;
        }
        else
        {
            MaxWidth = double.PositiveInfinity;
            MaxHeight = double.PositiveInfinity;
        }
    }

    void Window_Closing(object sender, CancelEventArgs e)
    {
        if (!_closing && _cfg.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            try { _tray?.ShowBalloonTip(1500, "PhoenixNG", "Minimized to tray", WinForms.ToolTipIcon.Info); } catch { }
        }
        else Shutdown();
    }

    void Shutdown()
    {
        _closing = true;
        try { _traffic.Stop(); } catch { }
        try { _core?.Dispose(); } catch { }
        if (_proxyApplied) { try { SystemProxy.Clear(); } catch { } }
        try
        {
            if (_hs != null)
            {
                Hotkey.Unregister(_hs, 1);
                Hotkey.Unregister(_hs, 2);
                Hotkey.Unregister(_hs, 3);
            }
        }
        catch { }
        Store.Save(_cfg);
        if (_tray != null) { try { _tray.Visible = false; _tray.Dispose(); } catch { } }
    }

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            OpenPalette();
            e.Handled = true;
        }
    }

    void OpenPalette()
    {
        var items = new List<(string label, string code)>
        {
            (Lang.G("add"), "add"),
            (Lang.G("ping"), "ping"),
            (Lang.G("speed"), "speed"),
            (Lang.G("best"), "best"),
            (Lang.G("stats"), "stats"),
            (Lang.G("subs"), "subs"),
            (Lang.G("settings"), "settings"),
            (Lang.G("routing"), "routing")
        };
        foreach (var s in _cfg.Servers)
            items.Add((s.Remarks + " · " + s.Address, "srv:" + s.Id));
        var w = new CommandWindow(items) { Owner = this };
        if (w.ShowDialog() == true) RunCommand(w.SelectedCode);
    }

    void RunCommand(string code)
    {
        switch (code)
        {
            case "add": BtnAdd_Click(this, null!); break;
            case "ping": BtnPing_Click(this, null!); break;
            case "speed": BtnSpeed_Click(this, null!); break;
            case "best": BtnBest_Click(this, null!); break;
            case "stats": BtnStats_Click(this, null!); break;
            case "subs": BtnSubs_Click(this, null!); break;
            case "settings": BtnSettings_Click(this, null!); break;
            case "routing": BtnRouting_Click(this, null!); break;
            default:
                if (code.StartsWith("srv:"))
                {
                    var s = _cfg.Servers.FirstOrDefault(x => x.Id == code.Substring(4));
                    if (s != null)
                    {
                        Grid.SelectedItem = _rows.FirstOrDefault(x => x.Id == s.Id);
                        _ = ActivateAsync(s);
                    }
                }
                break;
        }
    }

    void LoadLogo()
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri("pack://application:,,,/Assets/logo.png", UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            LogoImg.Source = bmp;
        }
        catch { try { LogoImg.Visibility = Visibility.Collapsed; } catch { } }
    }

    static string Ver() => System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";

    void TopBar_Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        DependencyObject? s = e.Source as DependencyObject;
        while (s != null) { if (s is Button) return; s = VisualTreeHelper.GetParent(s); }
        try { DragMove(); e.Handled = true; } catch { }
    }

    internal void SmokeSeed()
    {
        _cfg.Servers.Add(new ServerItem { Type = "VLESS", Address = "example.com", Port = 443, Remarks = "demo-vless", DelayMs = 87, SpeedMbps = 12.5, SubGroup = "Manual", TotalUp = 123456, TotalDown = 987654 });
        _cfg.Servers.Add(new ServerItem { Type = "SS", Address = "1.2.3.4", Port = 8388, Remarks = "demo-ss", DelayMs = 320, SubGroup = "Sub1" });
        _cfg.Servers.Add(new ServerItem { Type = "Trojan", Address = "t.example.org", Port = 443, Remarks = "demo-trojan", SubGroup = "Sub1" });
        _cfg.ActiveServerId = _cfg.Servers[0].Id;
        RefreshGroups();
        RefreshGrid();
        UpdateStatus();
    }

    void OnThemeChanged()
    {
        try { Dispatcher.Invoke(() => { RefreshLogColors(); UpdateStatus(); }); } catch { }
    }

    void RefreshLogColors()
    {
        TxtLog.Document.Blocks.Clear();
        string f = (TxtLogFilter.Text ?? "").ToLowerInvariant();
        lock (_logBuf)
        {
            foreach (var (line, level) in _logBuf.Where(x => f == "" || x.line.ToLowerInvariant().Contains(f)).TakeLast(2000))
            {
                var p = new Paragraph(new Run(line)) { Margin = new Thickness(0) };
                p.Foreground = LogColor(new LogLine(DateTime.Now, level, line));
                TxtLog.Document.Blocks.Add(p);
            }
        }
        TxtLog.ScrollToEnd();
    }

    static Brush LogColor(LogLine l)
    {
        if (l.Level == "error") return (Brush)Application.Current.FindResource("Bad");
        if (l.Level == "warning") return (Brush)Application.Current.FindResource("Warn");
        if (l.Level == "debug") return (Brush)Application.Current.FindResource("SubText");
        if (l.Message.Contains("[core]")) return (Brush)Application.Current.FindResource("Accent");
        return (Brush)Application.Current.FindResource("Text");
    }

    void BtnLang_Click(object sender, RoutedEventArgs e)
    {
        Lang.Cur = Lang.Cur == "fa" ? "en" : "fa";
        _cfg.Language = Lang.Cur;
        Store.Save(_cfg);
        ApplyLanguage();
    }

    void BtnTheme_Click(object sender, RoutedEventArgs e)
    {
        _cfg.Theme = _cfg.Theme == "dark" ? "light" : "dark";
        Store.Save(_cfg);
        Theme.Apply(_cfg.Theme);
        BtnTheme.Content = _cfg.Theme == "dark" ? "☀" : "☾";
    }

    void BtnPal_Click(object sender, RoutedEventArgs e) => OpenPalette();

    void Fab_Click(object sender, RoutedEventArgs e)
    {
        if (_core is { IsRunning: true }) { Disconnect(); return; }
        var s = Sel ?? _cfg.Servers.FirstOrDefault(x => x.Id == _cfg.ActiveServerId) ?? _cfg.Servers.FirstOrDefault();
        if (s != null) _ = ActivateAsync(s);
        else BtnAdd_Click(sender, e);
    }

    void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var w = new AddServerWindow(null) { Owner = this };
        if (w.ShowDialog() == true && w.Result != null)
        {
            _cfg.Servers.Add(w.Result);
            Store.Save(_cfg);
            RefreshGroups();
            RefreshGrid();
            Logger.Info("Server added: " + w.Result.Remarks);
        }
    }

    void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (Sel == null) { Msg(Lang.G("selectfirst")); return; }
        var w = new AddServerWindow(Sel) { Owner = this };
        if (w.ShowDialog() == true && w.Result != null)
        {
            int idx = _cfg.Servers.FindIndex(x => x.Id == w.Result.Id);
            if (idx >= 0) _cfg.Servers[idx] = w.Result;
            Store.Save(_cfg);
            RefreshGroups();
            RefreshGrid();
        }
    }

    void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Sel != null) _ = ActivateAsync(Sel);
    }

    async void BtnPing_Click(object sender, RoutedEventArgs e)
    {
        var list = _rows.ToList();
        if (list.Count == 0) return;
        Logger.Info("Testing delay (" + list.Count + ") ...");
        BtnPing.IsEnabled = false;
        await Task.WhenAll(list.Select(async s =>
        {
            s.DelayMs = await NetworkTest.TcpPingAsync(s.Address, s.Port, 3000);
        }));
        BtnPing.IsEnabled = true;
        Store.Save(_cfg);
        Grid.Items.Refresh();
        UpdateStatus();
        Logger.Info("Delay test done.");
    }

    async void BtnSpeed_Click(object sender, RoutedEventArgs e)
    {
        var act = _cfg.Servers.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
        if (act == null || _core is not { IsRunning: true }) { Msg(Lang.G("needactive")); return; }
        Logger.Info("Speed test ...");
        BtnSpeed.IsEnabled = false;
        double v = await NetworkTest.SpeedTestAsync("http://127.0.0.1:" + _cfg.HttpPort);
        BtnSpeed.IsEnabled = true;
        act.SpeedMbps = v;
        Store.Save(_cfg);
        Grid.Items.Refresh();
        UpdateStatus();
        Logger.Info("Speed: " + (v < 0 ? "failed" : v.ToString("F1") + " MB/s"));
    }

    void BtnBest_Click(object sender, RoutedEventArgs e)
    {
        var best = _cfg.Servers.Where(s => s.DelayMs >= 0).OrderBy(s => s.DelayMs).FirstOrDefault();
        if (best == null) { BtnPing_Click(sender, e); return; }
        Grid.SelectedItem = _rows.FirstOrDefault(x => x.Id == best.Id);
        _ = ActivateAsync(best);
    }

    void BtnStats_Click(object sender, RoutedEventArgs e)
    {
        StatsPanel.Visibility = StatsPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed : Visibility.Visible;
    }

    void TxtFilter_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) RefreshGrid();
    }

    void CmbGroup_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        RefreshGrid();
    }

    void BtnReload_Click(object sender, RoutedEventArgs e)
    {
        RefreshGroups();
        RefreshGrid();
        Logger.Info("List reloaded.");
    }

    void BtnHelp_Click(object sender, RoutedEventArgs e)
    {
        Msg("PhoenixNG v" + Ver() + "\nOpen-source Windows proxy client (MIT).\nCores: Xray / sing-box / mihomo.\nHotkeys: Ctrl+Shift+P show, Ctrl+Shift+S proxy, Ctrl+Shift+T TUN, Ctrl+K commands.");
    }

    void BtnSubs_Click(object sender, RoutedEventArgs e)
    {
        var w = new SubscriptionWindow(_cfg) { Owner = this };
        if (w.ShowDialog() == true) _ = RefreshSubsAsync();
    }

    async Task RefreshSubsAsync()
    {
        var svc = new SubscriptionService();
        foreach (var sub in _cfg.Subs.Where(x => x.Enabled && x.Url != "").ToList())
        {
            Logger.Info("Updating " + sub.Name + " ...");
            var (ok, msg, items) = await svc.UpdateAsync(sub.Url, sub.Name);
            if (ok)
            {
                _cfg.Servers.RemoveAll(s => s.SubGroup == sub.Name);
                _cfg.Servers.AddRange(items);
                sub.LastUpdated = DateTimeOffset.Now;
                sub.NodeCount = items.Count;
                Logger.Info(sub.Name + ": " + msg);
            }
            else Logger.Error(sub.Name + ": " + msg);
        }
        Store.Save(_cfg);
        RefreshGroups();
        RefreshGrid();
    }

    void BtnRouting_Click(object sender, RoutedEventArgs e)
    {
        var w = new RoutingWindow(_cfg) { Owner = this };
        if (w.ShowDialog() == true)
        {
            Store.Save(_cfg);
            CmbRoute.SelectedIndex = (int)_cfg.RouteMode;
            var act = _cfg.Servers.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
            if (act != null && _core is { IsRunning: true }) _ = ActivateAsync(act);
        }
    }

    void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        var w = new SettingsWindow(_cfg) { Owner = this };
        if (w.ShowDialog() == true)
        {
            Store.Save(_cfg);
            Logger.SetLevel(_cfg.LogLevel);
            Theme.Apply(_cfg.Theme);
            ApplyLanguage();
            ChkTun.IsChecked = _cfg.TunEnabled;
            var act = _cfg.Servers.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
            if (act != null && _core is { IsRunning: true }) _ = ActivateAsync(act);
        }
    }

    void CmbProxy_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || CmbProxy.SelectedIndex < 0) return;
        _cfg.ProxyMode = (ProxyMode)CmbProxy.SelectedIndex;
        Store.Save(_cfg);
        if (_core is { IsRunning: true }) ApplyProxy();
    }

    void CmbRoute_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || CmbRoute.SelectedIndex < 0) return;
        _cfg.RouteMode = (RouteMode)CmbRoute.SelectedIndex;
        Store.Save(_cfg);
        var act = _cfg.Servers.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
        if (act != null && _core is { IsRunning: true }) _ = ActivateAsync(act);
    }

    void ChkTun_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _cfg.TunEnabled = ChkTun.IsChecked == true;
        Store.Save(_cfg);
        var act = _cfg.Servers.FirstOrDefault(s => s.Id == _cfg.ActiveServerId);
        if (act != null && _core is { IsRunning: true }) _ = ActivateAsync(act);
        Logger.Info("TUN: " + (_cfg.TunEnabled ? "ON (needs Admin + sing-box/mihomo)" : "OFF"));
    }

    void CmbLogLevel_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || CmbLogLevel.SelectedItem == null) return;
        _cfg.LogLevel = (string)CmbLogLevel.SelectedItem;
        Logger.SetLevel(_cfg.LogLevel);
        Store.Save(_cfg);
    }

    void BtnClearLog_Click(object sender, RoutedEventArgs e)
    {
        lock (_logBuf) _logBuf.Clear();
        TxtLog.Document.Blocks.Clear();
    }

    void TxtLogFilter_Changed(object sender, TextChangedEventArgs e)
    {
        RefreshLogColors();
    }

    void CtxAdd_Click(object sender, RoutedEventArgs e) => BtnAdd_Click(sender, e);

    void CtxImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string text = Clipboard.GetText();
            var items = SubscriptionService.ParseContent(text, "Import");
            foreach (var it in items) _cfg.Servers.Add(it);
            Store.Save(_cfg);
            RefreshGroups();
            RefreshGrid();
            Logger.Info("Imported " + items.Count + " servers from clipboard.");
        }
        catch (Exception ex) { Msg(ex.Message); }
    }

    void CtxCopy_Click(object sender, RoutedEventArgs e)
    {
        if (Sel == null) { Msg(Lang.G("selectfirst")); return; }
        try { Clipboard.SetText(LinkParser.BuildShareLink(Sel)); } catch { }
    }

    void CtxActive_Click(object sender, RoutedEventArgs e)
    {
        if (Sel == null) { Msg(Lang.G("selectfirst")); return; }
        _ = ActivateAsync(Sel);
    }

    void CtxRemove_Click(object sender, RoutedEventArgs e)
    {
        if (Sel == null) return;
        bool wasActive = Sel.Id == _cfg.ActiveServerId;
        if (wasActive) Disconnect(true);
        _cfg.Servers.RemoveAll(x => x.Id == Sel.Id);
        Store.Save(_cfg);
        RefreshGroups();
        RefreshGrid();
    }

    async void CtxPing_Click(object sender, RoutedEventArgs e)
    {
        if (Sel == null) return;
        var s = Sel;
        s.DelayMs = await NetworkTest.TcpPingAsync(s.Address, s.Port, 3000);
        Store.Save(_cfg);
        Grid.Items.Refresh();
        UpdateStatus();
    }

    void CtxShare_Click(object sender, RoutedEventArgs e)
    {
        if (Sel == null) { Msg(Lang.G("selectfirst")); return; }
        new ShareWindow(Sel) { Owner = this }.ShowDialog();
    }
}
