using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PhoenixNG.Core;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class AddServerWindow : ChromeWindow
{
    public ServerItem? Result { get; private set; }
    readonly string _keepId;
    readonly string _keepSub;

    public AddServerWindow(ServerItem? existing)
    {
        InitializeComponent();
        CmbProto.ItemsSource = new[] { "VLESS", "VMess", "Trojan", "Shadowsocks", "Hysteria2", "TUIC", "WireGuard", "Socks", "HTTP" };
        CmbProto.SelectedIndex = 0;
        CmbEnc.ItemsSource = new[] { "auto", "aes-128-gcm", "chacha20-poly1305", "none" };
        CmbEnc.SelectedIndex = 0;
        CmbMethod.ItemsSource = new[] { "aes-256-gcm", "aes-128-gcm", "chacha20-ietf-poly1305", "2022-blake3-aes-128-gcm", "2022-blake3-aes-256-gcm" };
        CmbMethod.SelectedIndex = 0;
        CmbFlow.ItemsSource = new[] { "none", "xtls-rprx-vision" };
        CmbFlow.SelectedIndex = 0;
        CmbTrans.ItemsSource = new[] { "tcp", "ws", "grpc", "h2", "quic", "kcp" };
        CmbTrans.SelectedIndex = 0;
        CmbTls.ItemsSource = new[] { "tls", "reality", "none" };
        CmbTls.SelectedIndex = 0;
        TxtPort.Text = "443";
        BtnGen.Content = Lang.G("gen");
        BtnOK.Content = Lang.G("ok");
        BtnCancel.Content = Lang.G("cancel");
        if (existing != null)
        {
            _keepId = existing.Id;
            _keepSub = existing.SubGroup;
            Prefill(existing);
        }
        else
        {
            _keepId = Guid.NewGuid().ToString("N");
            _keepSub = "Manual";
            TxtId.Text = Guid.NewGuid().ToString();
        }
        CmbProto.SelectionChanged += (_, _) => ApplyProto();
        ApplyProto();
    }

    void Sel(ComboBox c, string v)
    {
        if (v != null && c.Items.Contains(v)) c.SelectedItem = v;
        else c.SelectedIndex = 0;
    }

    void Prefill(ServerItem s)
    {
        Sel(CmbProto, s.Type switch { "SS" => "Shadowsocks", "HY2" => "Hysteria2", "WG" => "WireGuard", _ => s.Type });
        TxtAddr.Text = s.Address;
        TxtPort.Text = s.Port.ToString();
        TxtAlias.Text = s.Remarks;
        TxtId.Text = s.IdOrUser;
        TxtUser.Text = s.IdOrUser;
        TxtPass.Text = s.Password;
        Sel(CmbEnc, s.Security);
        Sel(CmbMethod, s.Security);
        Sel(CmbFlow, s.Flow == "" ? "none" : s.Flow);
        Sel(CmbTrans, s.Transport);
        Sel(CmbTls, s.Tls);
        TxtHost.Text = s.Host;
        TxtPath.Text = s.Path;
        TxtObfs.Text = s.Obfs;
        TxtPriv.Text = s.IdOrUser;
        TxtPub.Text = s.Password;
        TxtPKey.Text = s.PublicKey;
        TxtShort.Text = s.ShortId;
    }

    void HideAll()
    {
        RowId.Visibility = Visibility.Collapsed;
        RowUser.Visibility = Visibility.Collapsed;
        RowPass.Visibility = Visibility.Collapsed;
        RowEnc.Visibility = Visibility.Collapsed;
        RowMethod.Visibility = Visibility.Collapsed;
        RowFlow.Visibility = Visibility.Collapsed;
        RowTrans.Visibility = Visibility.Collapsed;
        RowHost.Visibility = Visibility.Collapsed;
        RowPath.Visibility = Visibility.Collapsed;
        RowTls.Visibility = Visibility.Collapsed;
        RowObfs.Visibility = Visibility.Collapsed;
        RowPriv.Visibility = Visibility.Collapsed;
        RowPub.Visibility = Visibility.Collapsed;
        RowPKey.Visibility = Visibility.Collapsed;
        RowShort.Visibility = Visibility.Collapsed;
    }

    void ApplyProto()
    {
        string p = (CmbProto.SelectedItem as string) ?? "VLESS";
        HideAll();
        switch (p)
        {
            case "VLESS":
                RowId.Visibility = RowEnc.Visibility = RowFlow.Visibility = Visibility.Visible;
                RowTrans.Visibility = RowHost.Visibility = RowPath.Visibility = Visibility.Visible;
                RowTls.Visibility = RowPKey.Visibility = RowShort.Visibility = Visibility.Visible;
                break;
            case "VMess":
                RowId.Visibility = RowEnc.Visibility = Visibility.Visible;
                RowTrans.Visibility = RowHost.Visibility = RowPath.Visibility = Visibility.Visible;
                RowTls.Visibility = Visibility.Visible;
                break;
            case "Trojan":
                RowPass.Visibility = Visibility.Visible;
                RowTrans.Visibility = RowHost.Visibility = RowPath.Visibility = Visibility.Visible;
                RowTls.Visibility = Visibility.Visible;
                break;
            case "Shadowsocks":
                RowPass.Visibility = RowMethod.Visibility = Visibility.Visible;
                break;
            case "Hysteria2":
                RowPass.Visibility = RowObfs.Visibility = RowTls.Visibility = Visibility.Visible;
                break;
            case "TUIC":
                RowId.Visibility = RowPass.Visibility = RowHost.Visibility = Visibility.Visible;
                RowTls.Visibility = Visibility.Visible;
                break;
            case "WireGuard":
                RowPriv.Visibility = RowPub.Visibility = Visibility.Visible;
                break;
            default:
                RowUser.Visibility = RowPass.Visibility = Visibility.Visible;
                break;
        }
        Title = "Server [" + p + "]";
    }

    void BtnGen_Click(object sender, RoutedEventArgs e) => TxtId.Text = Guid.NewGuid().ToString();

    void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Filter = "Text|*.txt;*.json;*.yaml|All|*.*" };
        if (d.ShowDialog() != true) return;
        try
        {
            var items = SubscriptionService.ParseContent(File.ReadAllText(d.FileName), "Import");
            if (items.Count == 0) { MessageDialog.Show("No links found.", "PhoenixNG"); return; }
            Prefill(items[0]);
            ApplyProto();
        }
        catch (Exception ex) { MessageDialog.Show(ex.Message, "PhoenixNG"); }
    }

    void BtnOK_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtAddr.Text))
        {
            MessageDialog.Show("Address is required.", "PhoenixNG");
            return;
        }
        if (!int.TryParse(TxtPort.Text.Trim(), out int port) || port < 1 || port > 65535)
        {
            MessageDialog.Show("Port must be 1-65535.", "PhoenixNG");
            return;
        }
        string proto = (CmbProto.SelectedItem as string) ?? "VLESS";
        string type = proto switch { "Shadowsocks" => "SS", "Hysteria2" => "HY2", "WireGuard" => "WG", _ => proto };
        string flow = (CmbFlow.SelectedItem as string) ?? "none";
        Result = new ServerItem
        {
            Id = _keepId,
            Type = type,
            Address = TxtAddr.Text.Trim(),
            Port = port,
            Remarks = TxtAlias.Text.Trim(),
            IdOrUser = type == "WG" ? TxtPriv.Text.Trim() : (type is "Socks" or "HTTP" ? TxtUser.Text.Trim() : TxtId.Text.Trim()),
            Password = type == "WG" ? TxtPub.Text.Trim() : TxtPass.Text,
            Security = type == "SS" ? ((CmbMethod.SelectedItem as string) ?? "aes-256-gcm") : ((CmbEnc.SelectedItem as string) ?? "auto"),
            Flow = flow == "none" ? "" : flow,
            Transport = (CmbTrans.SelectedItem as string) ?? "tcp",
            Host = TxtHost.Text.Trim(),
            Path = TxtPath.Text.Trim(),
            Tls = (CmbTls.SelectedItem as string) ?? "tls",
            Obfs = TxtObfs.Text.Trim(),
            PublicKey = TxtPKey.Text.Trim(),
            ShortId = TxtShort.Text.Trim(),
            SubGroup = _keepSub
        };
        DialogResult = true;
    }
}
