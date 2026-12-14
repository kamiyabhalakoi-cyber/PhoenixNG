using System.Windows;
using System.Windows.Media;

namespace PhoenixNG.Helpers;

public static class Theme
{
    public static event Action? Changed;

    public static void Apply(string theme)
    {
        var r = Application.Current.Resources;
        bool dark = theme == "dark";

        r["BgGrad"] = dark
            ? Grad("#0B1026", "#1C1030", "#0E2233", "#0B1F1A")
            : Grad("#E8F1FF", "#F3E9FF", "#FFEEF5", "#E6FFF4");
        r["GhostGrad"] = dark
            ? Ghost("#2EFFFFFF", "#14FFFFFF")
            : Ghost("#D9FFFFFF", "#8CFFFFFF");

        Set(r, "Blob1", dark ? "#14315C" : "#BCD7FF");
        Set(r, "Blob2", dark ? "#3B1D5E" : "#E3C8FF");
        Set(r, "Blob3", dark ? "#5E1E3A" : "#FFC9DD");
        Set(r, "Blob4", dark ? "#0F3D2E" : "#C2F5D8");
        Set(r, "GlassBg", dark ? "#8C1E1E28" : "#8CFFFFFF");
        Set(r, "GlassStroke", dark ? "#24FFFFFF" : "#BFFFFFFF");
        Set(r, "Line", dark ? "#1FFFFFFF" : "#243C3C43");
        Set(r, "LineHover", dark ? "#40FFFFFF" : "#663C3C43");
        Set(r, "Surface", dark ? "#8C2E2E3A" : "#99FFFFFF");
        Set(r, "Ctl", dark ? "#9916161E" : "#BFFFFFFF");
        Set(r, "Inp", dark ? "#B30E0E16" : "#EBFFFFFF");
        Set(r, "Dlg", dark ? "#E61C1C26" : "#DBFFFFFF");
        Set(r, "Thead", dark ? "#E00E0E16" : "#E6F8F8FC");
        Set(r, "ChipBg", dark ? "#330A84FF" : "#1F007AFF");
        Set(r, "SwOff", dark ? "#48484E" : "#D1D1D6");
        Set(r, "AccTint", dark ? "#5AB0FF" : "#0A5CC2");
        Set(r, "RowHover", dark ? "#210A84FF" : "#12007AFF");
        Set(r, "RowSel", dark ? "#470A84FF" : "#29007AFF");
        Set(r, "Text", dark ? "#F2F2F5" : "#1D1D1F");
        Set(r, "SubText", dark ? "#A1A1A8" : "#6E6E73");
        Set(r, "Accent", dark ? "#0A84FF" : "#007AFF");
        Set(r, "Good", dark ? "#4ADE80" : "#16A34A");
        Set(r, "Bad", dark ? "#F87171" : "#DC2626");
        Set(r, "Warn", dark ? "#FBBF24" : "#D97706");
        Set(r, "Bg0", dark ? "#14161C" : "#F2F4F9");
        Set(r, "Bg1", dark ? "#1C1F27" : "#FFFFFF");
        Set(r, "Card", dark ? "#22262F" : "#FFFFFF");
        Set(r, "CardBorder", dark ? "#353B49" : "#E0E4EC");
        Set(r, "InputBg", dark ? "#171A21" : "#FFFFFF");

        SetC(r, "RowSelC", dark ? "#470A84FF" : "#29007AFF");
        SetC(r, "RowHoverC", dark ? "#210A84FF" : "#12007AFF");
        SetC(r, "TextC", dark ? "#F2F2F5" : "#1D1D1F");
        SetC(r, "InpC", dark ? "#FF14141C" : "#FFFFFFFF");
        SetC(r, "DlgC", dark ? "#FF23232E" : "#FFFFFFFF");
        SetC(r, "ShadowCol", dark ? "#FF000000" : "#FF1F2687");
        try { Changed?.Invoke(); } catch { }
    }

    static LinearGradientBrush Grad(string c0, string c1, string c2, string c3)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        b.GradientStops.Add(new GradientStop(C(c0), 0));
        b.GradientStops.Add(new GradientStop(C(c1), 0.4));
        b.GradientStops.Add(new GradientStop(C(c2), 0.7));
        b.GradientStops.Add(new GradientStop(C(c3), 1));
        return b;
    }

    static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex)!;

    static LinearGradientBrush Ghost(string a, string b) => new(
        new GradientStopCollection { new GradientStop(C(a), 0), new GradientStop(C(b), 1) },
        new Point(0.5, 0), new Point(0.5, 1));

    static void Set(ResourceDictionary r, string key, string hex)
    {
        var b = new SolidColorBrush(C(hex));
        if (r.Contains(key)) r[key] = b;
        else r.Add(key, b);
    }

    static void SetC(ResourceDictionary r, string key, string hex)
    {
        var c = C(hex);
        if (r.Contains(key)) r[key] = c;
        else r.Add(key, c);
    }
}
