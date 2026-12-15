using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PhoenixNG.Core;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class SubscriptionWindow : ChromeWindow
{
    readonly AppConfig _cfg;
    readonly ObservableCollection<SubItem> _subs = new();

    public SubscriptionWindow(AppConfig cfg)
    {
        InitializeComponent();
        _cfg = cfg;
        foreach (var s in cfg.Subs)
            _subs.Add(new SubItem { Name = s.Name, Url = s.Url, Enabled = s.Enabled, LastUpdated = s.LastUpdated, NodeCount = s.NodeCount });
        Lst.ItemsSource = _subs;
        Lst.DisplayMemberPath = "Name";
        Title = Lang.G("title_subs");
        BtnAdd.Content = Lang.G("add");
        BtnRemove.Content = Lang.G("remove");
        BtnUpdate.Content = Lang.G("update");
        BtnOK.Content = Lang.G("ok");
        BtnCancel.Content = Lang.G("cancel");
    }

    void Lst_Changed(object sender, SelectionChangedEventArgs e)
    {
        LblUrl.Text = (Lst.SelectedItem as SubItem)?.Url ?? "";
    }

    void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        string url = TxtUrl.Text.Trim();
        if (url == "") return;
        string name;
        try { name = new Uri(url).Host; }
        catch { name = url.Substring(0, Math.Min(24, url.Length)); }
        _subs.Add(new SubItem { Name = name, Url = url, Enabled = true });
        TxtUrl.Clear();
    }

    void BtnRemove_Click(object sender, RoutedEventArgs e)
    {
        if (Lst.SelectedItem is SubItem s) _subs.Remove(s);
    }

    async void BtnUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (Lst.SelectedItem is not SubItem s) return;
        BtnUpdate.IsEnabled = false;
        try
        {
            var svc = new SubscriptionService();
            var (ok, msg, items) = await svc.UpdateAsync(s.Url, s.Name);
            if (ok)
            {
                s.NodeCount = items.Count;
                s.LastUpdated = DateTimeOffset.Now;
                Lst.Items.Refresh();
            }
            MessageDialog.Show(ok ? msg : ("Failed: " + msg), "PhoenixNG");
        }
        finally { BtnUpdate.IsEnabled = true; }
    }

    void BtnOK_Click(object sender, RoutedEventArgs e)
    {
        _cfg.Subs.Clear();
        foreach (var s in _subs) _cfg.Subs.Add(s);
        DialogResult = true;
    }
}
