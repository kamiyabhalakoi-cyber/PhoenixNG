using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PhoenixNG.Helpers;

namespace PhoenixNG.Views;

public partial class CommandWindow : ChromeWindow
{
    readonly List<(string label, string code)> _all;
    List<(string label, string code)> _view = new();
    public string SelectedCode { get; private set; } = "";

    public CommandWindow(List<(string label, string code)> items)
    {
        InitializeComponent();
        _all = items;
        Title = Lang.G("title_cmd");
        Refresh("");
        TxtFilter.Focus();
    }

    void Refresh(string q)
    {
        q = (q ?? "").ToLowerInvariant();
        _view = _all.Where(x => q == "" || x.label.ToLowerInvariant().Contains(q)).ToList();
        Lst.ItemsSource = _view.Select(x => x.label).ToList();
        if (_view.Count > 0) Lst.SelectedIndex = 0;
    }

    void Accept()
    {
        int i = Lst.SelectedIndex;
        if (i >= 0 && i < _view.Count)
        {
            SelectedCode = _view[i].code;
            DialogResult = true;
        }
    }

    void TxtFilter_Changed(object sender, TextChangedEventArgs e) => Refresh(TxtFilter.Text);

    void Lst_DoubleClick(object sender, MouseButtonEventArgs e) => Accept();

    void Lst_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { Accept(); e.Handled = true; }
    }

    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { DialogResult = false; Close(); }
        else if (e.Key == Key.Enter && TxtFilter.IsFocused) { Accept(); e.Handled = true; }
    }
}
