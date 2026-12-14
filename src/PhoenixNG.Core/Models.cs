using System.Text.Json.Serialization;

namespace PhoenixNG.Core;

public enum CoreType { Xray, SingBox, Mihomo }
public enum ProxyMode { Clear, Auto, Pac, Keep }
public enum RouteMode { Global, Whitelist, Blacklist, Custom }

public sealed class ServerItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Type { get; set; } = "VLESS"; // VLESS VMess Trojan SS HY2 TUIC WG Socks HTTP
    public string Remarks { get; set; } = "";
    public string Address { get; set; } = "";
    public int Port { get; set; } = 443;
    public string Transport { get; set; } = "tcp";
    public string Tls { get; set; } = "tls"; // tls | reality | none
    public string SubGroup { get; set; } = "Manual";
    public string Flow { get; set; } = "";
    public string Security { get; set; } = "auto";
    public string Host { get; set; } = "";
    public string Path { get; set; } = "";
    public string Sni { get; set; } = "";
    public string Fingerprint { get; set; } = "chrome";
    public string Alpn { get; set; } = "";
    public string IdOrUser { get; set; } = ""; // uuid / username / wireguard private key
    public string Password { get; set; } = ""; // password / wireguard peer public key
    public string Obfs { get; set; } = "";
    public string PublicKey { get; set; } = ""; // reality public key
    public string ShortId { get; set; } = "";   // reality short id
    public int DelayMs { get; set; } = -1;
    public double SpeedMbps { get; set; } = -1;
    public long TotalUp { get; set; } = 0;
    public long TotalDown { get; set; } = 0;

    [JsonIgnore] public string DelayText => DelayMs < 0 ? "—" : DelayMs + " ms";
    [JsonIgnore] public string SpeedText => SpeedMbps < 0 ? "—" : SpeedMbps.ToString("F1");
    [JsonIgnore] public string TotalUpText => Fmt(TotalUp);
    [JsonIgnore] public string TotalDownText => Fmt(TotalDown);
    [JsonIgnore] public string TagColor => Type switch
    {
        "VLESS" => "#0A84FF",
        "VMess" => "#7D5CFF",
        "Trojan" => "#FF6482",
        "SS" => "#22C55E",
        "HY2" => "#F59E0B",
        "TUIC" => "#06B6D4",
        "WG" => "#EF4444",
        "Socks" => "#8E8E93",
        "HTTP" => "#64D2FF",
        _ => "#0A84FF"
    };
    [JsonIgnore] public string DelayColor => DelayMs < 0 ? "#8E8E93" : DelayMs < 150 ? "#22C55E" : DelayMs < 400 ? "#F59E0B" : "#EF4444";
    [JsonIgnore] public string SpeedColor => SpeedMbps < 0 ? "#8E8E93" : "#0A84FF";

    public static string Fmt(long n)
    {
        if (n < 1024) return n + " B";
        if (n < 1048576) return (n / 1024.0).ToString("F1") + " KB";
        if (n < 1073741824) return (n / 1048576.0).ToString("F1") + " MB";
        return (n / 1073741824.0).ToString("F2") + " GB";
    }
}

public sealed class SubItem
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public DateTimeOffset? LastUpdated { get; set; }
    public int NodeCount { get; set; }
}

public sealed class RouteRule
{
    public string Value { get; set; } = "";
    public string Kind { get; set; } = "domain"; // domain | ip | port | protocol
    public string Action { get; set; } = "proxy"; // proxy | direct | block
    public bool Enabled { get; set; } = true;
}

public sealed class AppConfig
{
    public string Language { get; set; } = "fa";
    public string Theme { get; set; } = "light";
    public int MixedPort { get; set; } = 10808;
    public int SocksPort { get; set; } = 10808;
    public int HttpPort { get; set; } = 10809;
    public bool AllowLan { get; set; } = false;
    public bool AutoStart { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public string LogLevel { get; set; } = "warning";
    public bool Sniffing { get; set; } = true;
    public bool Mux { get; set; } = false;
    public bool TunEnabled { get; set; } = false;
    public string TunStack { get; set; } = "system";
    public int TunMtu { get; set; } = 9000;
    public string DnsServers { get; set; } = "8.8.8.8,1.1.1.1";
    public bool DnsHijack { get; set; } = true;
    public bool FakeDns { get; set; } = false;
    public CoreType CoreType { get; set; } = CoreType.Xray;
    public string CorePath { get; set; } = "";
    public ProxyMode ProxyMode { get; set; } = ProxyMode.Clear;
    public RouteMode RouteMode { get; set; } = RouteMode.Whitelist;
    public string ActiveServerId { get; set; } = "";
    public List<ServerItem> Servers { get; set; } = new();
    public List<SubItem> Subs { get; set; } = new();
    public List<RouteRule> Rules { get; set; } = new();
}
