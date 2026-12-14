using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace PhoenixNG.Helpers;

/// <summary>Real global hotkeys via Win32 RegisterHotKey.</summary>
public static class Hotkey
{
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public static void Register(HwndSource src, int id, ModifierKeys mod, Key key)
    {
        uint m = 0;
        if (mod.HasFlag(ModifierKeys.Alt)) m |= 1;
        if (mod.HasFlag(ModifierKeys.Control)) m |= 2;
        if (mod.HasFlag(ModifierKeys.Shift)) m |= 4;
        if (mod.HasFlag(ModifierKeys.Windows)) m |= 8;
        try { RegisterHotKey(src.Handle, id, m, (uint)KeyInterop.VirtualKeyFromKey(key)); } catch { }
    }

    public static void Unregister(HwndSource src, int id)
    {
        try { UnregisterHotKey(src.Handle, id); } catch { }
    }
}
