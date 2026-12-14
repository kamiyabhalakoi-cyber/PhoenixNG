using System.Runtime.InteropServices;

namespace PhoenixNG.Core;

/// <summary>Sets the real Windows system proxy via WinINET per-connection options (no registry dependency).</summary>
public static class SystemProxy
{
    const int INTERNET_OPTION_PER_CONNECTION_OPTION = 75;
    const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
    const int INTERNET_OPTION_REFRESH = 37;
    const int OPT_FLAGS = 1;
    const int OPT_PROXY_SERVER = 2;
    const int OPT_PROXY_BYPASS = 3;
    const int OPT_AUTOCONFIG_URL = 4;
    const int PROXY_TYPE_DIRECT = 0x1;
    const int PROXY_TYPE_PROXY = 0x2;
    const int PROXY_TYPE_AUTO_PROXY_URL = 0x4;

    const string DefaultBypass = "localhost;127.*;192.168.*;10.*;172.16.*;172.31.*;<local>";

    [StructLayout(LayoutKind.Sequential)]
    struct Ft { public uint Low; public uint High; }

    [StructLayout(LayoutKind.Explicit)]
    struct OptVal
    {
        [FieldOffset(0)] public int IntValue;
        [FieldOffset(0)] public IntPtr StrValue;
        [FieldOffset(0)] public Ft FtValue;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    struct PerConnOption
    {
        public int Option;
        public OptVal Value;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    struct PerConnList
    {
        public int Size;
        public IntPtr Connection;
        public int OptionCount;
        public int OptionError;
        public IntPtr Options;
    }

    [DllImport("wininet.dll", SetLastError = true, CharSet = CharSet.Auto)]
    static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);

    static PerConnOption StrOpt(int o, string v)
        => new PerConnOption { Option = o, Value = new OptVal { StrValue = Marshal.StringToCoTaskMemAuto(v) } };

    static PerConnOption IntOpt(int o, int v)
        => new PerConnOption { Option = o, Value = new OptVal { IntValue = v } };

    static void Apply(PerConnOption[] opts)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("System proxy can only be changed on Windows.");
        int optSize = Marshal.SizeOf<PerConnOption>();
        IntPtr arr = Marshal.AllocCoTaskMem(optSize * opts.Length);
        try
        {
            for (int i = 0; i < opts.Length; i++)
                Marshal.StructureToPtr(opts[i], arr + i * optSize, false);
            var list = new PerConnList
            {
                Size = Marshal.SizeOf<PerConnList>(),
                Connection = IntPtr.Zero,
                OptionCount = opts.Length,
                OptionError = 0,
                Options = arr
            };
            IntPtr p = Marshal.AllocCoTaskMem(list.Size);
            try
            {
                Marshal.StructureToPtr(list, p, false);
                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_PER_CONNECTION_OPTION, p, list.Size);
            }
            finally { Marshal.FreeCoTaskMem(p); }
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);
        }
        finally
        {
            foreach (var o in opts)
                if ((o.Option == OPT_PROXY_SERVER || o.Option == OPT_PROXY_BYPASS || o.Option == OPT_AUTOCONFIG_URL)
                    && o.Value.StrValue != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(o.Value.StrValue);
            Marshal.FreeCoTaskMem(arr);
        }
    }

    public static void SetProxy(string host, int port, string? bypass = null)
        => Apply(new[]
        {
            IntOpt(OPT_FLAGS, PROXY_TYPE_PROXY),
            StrOpt(OPT_PROXY_SERVER, host + ":" + port),
            StrOpt(OPT_PROXY_BYPASS, string.IsNullOrEmpty(bypass) ? DefaultBypass : bypass)
        });

    public static void SetPac(string url)
        => Apply(new[]
        {
            IntOpt(OPT_FLAGS, PROXY_TYPE_AUTO_PROXY_URL),
            StrOpt(OPT_AUTOCONFIG_URL, url)
        });

    public static void Clear()
        => Apply(new[] { IntOpt(OPT_FLAGS, PROXY_TYPE_DIRECT) });
}
