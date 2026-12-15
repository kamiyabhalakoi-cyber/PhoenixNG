using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PhoenixNG.Core;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class RoutingWindow : ChromeWindow
{
    readonly AppConfig _cfg;
    readonly ObservableCollection<RouteRule> _rules = new();

    public RoutingWindow(AppConfig cfg)
    {
        InitializeComponent();
        _cfg = cfg;
        foreach (var r in cfg.Rules)
            _rules.Add(new RouteRule { Value = r.Value, Kind = r.Kind, Action = r.Action, Enabled = r.Enabled });
        GridRules.ItemsSource = _rules;
        CmbMode.ItemsSource = new[] { Lang.G("rt_global"), Lang.G("rt_white"), Lang.G("rt_black"), Lang.G("rt_custom") };
        CmbMode.SelectedIndex = (int)cfg.RouteMode;
        CmbKind.ItemsSource = new[] { "domain", "ip", "port", "protocol" };
        CmbKind.SelectedIndex = 0;
        CmbAction.ItemsSource = new[] { "proxy", "direct", "block" };
        CmbAction.SelectedIndex = 0;
        Title = Lang.G("title_route");
        BtnAddRule.Content = Lang.G("add");
        BtnOK.Content = Lang.G("ok");
        BtnCancel.Content = Lang.G("cancel");
    }

    void BtnAddRule_Click(object sender, RoutedEventArgs e)
    {
        string v = TxtVal.Text.Trim();
        if (v == "") return;
        _rules.Add(new RouteRule
        {
            Value = v,
            Kind = (CmbKind.SelectedItem as string) ?? "domain",
            Action = (CmbAction.SelectedItem as string) ?? "proxy",
            Enabled = true
        });
        TxtVal.Clear();
    }

    void BtnDelRule_Click(object sender, RoutedEventArgs e)
    {
        if (GridRules.SelectedItem is RouteRule r) _rules.Remove(r);
    }

    void BtnOK_Click(object sender, RoutedEventArgs e)
    {
        _cfg.RouteMode = (RouteMode)CmbMode.SelectedIndex;
        _cfg.Rules.Clear();
        foreach (var r in _rules) _cfg.Rules.Add(r);
        DialogResult = true;
    }
}
