using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using QRCoder;
using PhoenixNG.Core;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class ShareWindow : ChromeWindow
{
    readonly string _link;
    byte[] _png = Array.Empty<byte>();

    public ShareWindow(ServerItem s)
    {
        InitializeComponent();
        _link = LinkParser.BuildShareLink(s);
        TxtLink.Text = _link;
        Title = Lang.G("title_share");
        BtnCopy.Content = Lang.G("copy");
        BtnSave.Content = Lang.G("save_qr");
        BtnClose.Content = Lang.G("close");
        try
        {
            var gen = new QRCodeGenerator();
            var data = gen.CreateQrCode(_link, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(data);
            _png = png.GetGraphic(20);
            using var ms = new MemoryStream(_png);
            var img = new BitmapImage();
            img.BeginInit();
            img.StreamSource = ms;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            QrImg.Source = img;
        }
        catch { }
    }

    void BtnCopy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(_link); } catch { }
    }

    void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (_png.Length == 0) return;
        var d = new SaveFileDialog { Filter = "PNG|*.png", FileName = "server-qr.png" };
        if (d.ShowDialog() == true)
        {
            try { File.WriteAllBytes(d.FileName, _png); } catch { }
        }
    }
}
