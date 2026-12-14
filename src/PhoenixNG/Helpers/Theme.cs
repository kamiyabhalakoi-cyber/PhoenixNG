using System.Windows;
using System.Windows.Media;

namespace PhoenixNG.Helpers;

public static class Theme
{
    public static void Apply(string theme)
    {
        var r = Application.Current.Resources;
        if (theme == "dark")
        {
            Set(r, "Bg0", "#14161C");
            Set(r, "Bg1", "#1C1F27");
            Set(r, "Card", "#22262F");
            Set(r, "CardBorder", "#353B49");
            Set(r, "Text", "#F2F2F5");
            Set(r, "SubText", "#A1A1A8");
            Set(r, "InputBg", "#171A21");
            Set(r, "Accent", "#0A84FF");
            Set(r, "RowHover", "#24344D");
            Set(r, "RowSel", "#1B3A5C");
            Set(r, "Good", "#4ADE80");
            Set(r, "Bad", "#F87171");
            Set(r, "Warn", "#FBBF24");
        }
        else
        {
            Set(r, "Bg0", "#F2F4F9");
            Set(r, "Bg1", "#FFFFFF");
            Set(r, "Card", "#FFFFFF");
            Set(r, "CardBorder", "#E0E4EC");
            Set(r, "Text", "#1D1D1F");
            Set(r, "SubText", "#6E6E73");
            Set(r, "InputBg", "#FFFFFF");
            Set(r, "Accent", "#007AFF");
            Set(r, "RowHover", "#EAF3FF");
            Set(r, "RowSel", "#D3E8FF");
            Set(r, "Good", "#16A34A");
            Set(r, "Bad", "#DC2626");
            Set(r, "Warn", "#D97706");
        }
    }

    static void Set(ResourceDictionary r, string key, string hex)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex)!;
        if (r.Contains(key)) r[key] = new SolidColorBrush(c);
        else r.Add(key, new SolidColorBrush(c));
    }
}
