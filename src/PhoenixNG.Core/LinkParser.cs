using System.Text;
using System.Text.Json;

namespace PhoenixNG.Core;

/// <summary>Parses proxy share links (vmess/vless/trojan/ss/socks/http/hy2/tuic/wg) and builds them back.</summary>
public static class LinkParser
{
    public static bool TryParse(string? link, out ServerItem? item)
    {
        item = null;
        if (string.IsNullOrWhiteSpace(link)) return false;
        try
        {
            link = link.Trim();
            if (link.StartsWith("vmess://", StringComparison.OrdinalIgnoreCase))
                return TryVmess(link.Substring(8), out item);
            if (link.StartsWith("vless://", StringComparison.OrdinalIgnoreCase))
                return TryVless(link, out item);
            if (link.StartsWith("trojan://", StringComparison.OrdinalIgnoreCase))
                return TryTrojan(link, out item);
            if (link.StartsWith("ss://", StringComparison.OrdinalIgnoreCase))
                return TrySs(link.Substring(5), out item);
            if (link.StartsWith("socks://", StringComparison.OrdinalIgnoreCase) ||
                link.StartsWith("socks5://", StringComparison.OrdinalIgnoreCase))
                return TrySimple(link, "Socks", out item);
            if (link.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                link.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                if (link.IndexOf('@') < 0) return false; // plain https = subscription url, not a proxy
                return TrySimple(link, "HTTP", out item);
            }
            if (link.StartsWith("hysteria2://", StringComparison.OrdinalIgnoreCase) ||
                link.StartsWith("hy2://", StringComparison.OrdinalIgnoreCase))
                return TryHy2(link, out item);
            if (link.StartsWith("tuic://", StringComparison.OrdinalIgnoreCase))
                return TryTuic(link, out item);
            if (link.StartsWith("wireguard://", StringComparison.OrdinalIgnoreCase) ||
                link.StartsWith("wg://", StringComparison.OrdinalIgnoreCase))
                return TryWg(link, out item);
            return false;
        }
        catch { return false; }
    }

    static Dictionary<string, string> Query(Uri u)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var q = u.Query;
        if (string.IsNullOrEmpty(q)) return d;
        foreach (var part in q.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq < 0) d[Uri.UnescapeDataString(part)] = "";
            else d[Uri.UnescapeDataString(part.Substring(0, eq))] = Uri.UnescapeDataString(part.Substring(eq + 1));
        }
        return d;
    }

    static string Q(Dictionary<string, string> d, params string[] keys)
    {
        foreach (var k in keys)
            if (d.TryGetValue(k, out var v) && !string.IsNullOrEmpty(v)) return v;
        return "";
    }

    static string Or(string v, string d) => string.IsNullOrEmpty(v) ? d : v;
    static string B64Fix(string s)
    {
        s = s.Trim().Replace('-', '+').Replace('_', '/');
        int p = s.Length % 4;
        if (p > 0) s += new string('=', 4 - p);
        return s;
    }
    static string B64Str(string s) => Encoding.UTF8.GetString(Convert.FromBase64String(B64Fix(s)));
    static string Frag(Uri u)
    {
        var f = u.Fragment;
        if (string.IsNullOrEmpty(f)) return "";
        return Uri.UnescapeDataString(f.StartsWith("#") ? f.Substring(1) : f);
    }
    static int PortOr(Uri u, int def) => u.Port > 0 ? u.Port : def;

    static bool TryVmess(string payload, out ServerItem? item)
    {
        item = null;
        int hash = payload.IndexOf('#');
        string remark = hash >= 0 ? Uri.UnescapeDataString(payload.Substring(hash + 1)) : "";
        if (hash >= 0) payload = payload.Substring(0, hash);
        string json;
        try { json = B64Str(payload); } catch { return false; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            var el = doc.RootElement;
            string G(string n)
            {
                if (!el.TryGetProperty(n, out var v)) return "";
                return v.ValueKind == JsonValueKind.Number ? v.GetRawText() : (v.GetString() ?? "");
            }
            if (!int.TryParse(G("port"), out int port)) port = 443;
            item = new ServerItem
            {
                Type = "VMess",
                Address = G("add"),
                Port = port,
                IdOrUser = G("id"),
                Security = Or(G("scy"), "auto"),
                Transport = Or(G("net"), "tcp"),
                Tls = G("tls") == "tls" ? "tls" : "none",
                Host = G("host"),
                Path = G("path"),
                Fingerprint = Or(G("fp"), "chrome"),
                Remarks = string.IsNullOrEmpty(remark) ? G("ps") : remark,
                SubGroup = "Import"
            };
            return !string.IsNullOrWhiteSpace(item.Address);
        }
        catch { return false; }
    }

    static bool TryVless(string link, out ServerItem? item)
    {
        item = null;
        var u = new Uri(link);
        var q = Query(u);
        item = new ServerItem
        {
            Type = "VLESS",
            IdOrUser = Uri.UnescapeDataString(u.UserInfo),
            Address = u.Host,
            Port = PortOr(u, 443),
            Transport = Or(Q(q, "type", "net"), "tcp"),
            Tls = Or(Q(q, "security"), "none"),
            Flow = Q(q, "flow"),
            Host = Q(q, "host", "peer", "sni"),
            Path = Q(q, "path", "serviceName"),
            Sni = Q(q, "sni", "peer"),
            Fingerprint = Or(Q(q, "fp", "fingerprint"), "chrome"),
            Alpn = Q(q, "alpn"),
            PublicKey = Q(q, "pbk", "publicKey"),
            ShortId = Q(q, "sid", "shortId"),
            Security = Or(Q(q, "encryption"), "none"),
            Remarks = Frag(u),
            SubGroup = "Import"
        };
        return !string.IsNullOrWhiteSpace(item.Address) && !string.IsNullOrWhiteSpace(item.IdOrUser);
    }

    static bool TryTrojan(string link, out ServerItem? item)
    {
        item = null;
        var u = new Uri(link);
        var q = Query(u);
        item = new ServerItem
        {
            Type = "Trojan",
            Password = Uri.UnescapeDataString(u.UserInfo),
            Address = u.Host,
            Port = PortOr(u, 443),
            Transport = Or(Q(q, "type", "net"), "tcp"),
            Tls = Or(Q(q, "security"), "tls"),
            Host = Q(q, "host", "peer", "sni"),
            Path = Q(q, "path", "serviceName"),
            Sni = Q(q, "sni", "peer"),
            Fingerprint = "chrome",
            Alpn = Q(q, "alpn"),
            Remarks = Frag(u),
            SubGroup = "Import"
        };
        return !string.IsNullOrWhiteSpace(item.Address);
    }

    static bool TrySs(string payload, out ServerItem? item)
    {
        item = null;
        string remark = "";
        int hash = payload.IndexOf('#');
        if (hash >= 0) { remark = Uri.UnescapeDataString(payload.Substring(hash + 1)); payload = payload.Substring(0, hash); }
        int at = payload.LastIndexOf('@');
        if (at < 0) return false;
        string left = payload.Substring(0, at), right = payload.Substring(at + 1);
        string method, pass;
        if (left.Contains(':') && left.IndexOfAny(new[] { '+', '/', '=' }) < 0)
        {
            var sp = left.Split(':', 2);
            method = Uri.UnescapeDataString(sp[0]);
            pass = Uri.UnescapeDataString(sp[1]);
        }
        else
        {
            string dec;
            try { dec = B64Str(left); } catch { return false; }
            int c = dec.IndexOf(':');
            if (c < 0) return false;
            method = dec.Substring(0, c);
            pass = dec.Substring(c + 1);
        }
        int slash = right.IndexOf('/');
        if (slash >= 0) right = right.Substring(0, slash);
        int colon = right.LastIndexOf(':');
        if (colon < 0) return false;
        string host = right.Substring(0, colon).Trim('[', ']').Trim();
        // plugin options after ? are ignored
        int qm = right.IndexOf('?');
        string portStr = (qm >= 0 ? right.Substring(colon + 1, qm - colon - 1) : right.Substring(colon + 1));
        if (!int.TryParse(portStr, out int port)) return false;
        item = new ServerItem
        {
            Type = "SS", Security = method, Password = pass,
            Address = host, Port = port, Transport = "tcp", Tls = "none",
            Remarks = remark, SubGroup = "Import"
        };
        return true;
    }

    static bool TrySimple(string link, string type, out ServerItem? item)
    {
        item = null;
        var u = new Uri(link);
        string user = "", pass = "";
        var ui = u.UserInfo;
        if (!string.IsNullOrEmpty(ui))
        {
            int c = ui.IndexOf(':');
            if (c >= 0) { user = Uri.UnescapeDataString(ui.Substring(0, c)); pass = Uri.UnescapeDataString(ui.Substring(c + 1)); }
            else user = Uri.UnescapeDataString(ui);
        }
        item = new ServerItem
        {
            Type = type, IdOrUser = user, Password = pass,
            Address = u.Host, Port = PortOr(u, type == "HTTP" ? 8080 : 1080),
            Transport = "tcp", Tls = "none", Remarks = Frag(u), SubGroup = "Import"
        };
        return !string.IsNullOrWhiteSpace(item.Address);
    }

    static bool TryHy2(string link, out ServerItem? item)
    {
        item = null;
        var u = new Uri(link);
        var q = Query(u);
        string pw = Uri.UnescapeDataString(u.UserInfo);
        int c = pw.IndexOf(':');
        if (c >= 0) pw = pw.Substring(c + 1);
        item = new ServerItem
        {
            Type = "HY2", Password = pw, Address = u.Host, Port = PortOr(u, 8443),
            Transport = "h2", Tls = "tls", Host = Q(q, "sni", "peer"),
            Obfs = Q(q, "obfs"), Fingerprint = "chrome",
            Remarks = Frag(u), SubGroup = "Import"
        };
        return !string.IsNullOrWhiteSpace(item.Address);
    }

    static bool TryTuic(string link, out ServerItem? item)
    {
        item = null;
        var u = new Uri(link);
        var q = Query(u);
        string uuid = "", pass = "";
        var ui = Uri.UnescapeDataString(u.UserInfo);
        int c = ui.IndexOf(':');
        if (c >= 0) { uuid = ui.Substring(0, c); pass = ui.Substring(c + 1); }
        else uuid = ui;
        item = new ServerItem
        {
            Type = "TUIC", IdOrUser = uuid, Password = pass,
            Address = u.Host, Port = PortOr(u, 443), Transport = "quic", Tls = "tls",
            Host = Q(q, "sni", "peer"), Alpn = Q(q, "alpn"),
            Remarks = Frag(u), SubGroup = "Import"
        };
        return !string.IsNullOrWhiteSpace(item.Address) && uuid != "";
    }

    static bool TryWg(string link, out ServerItem? item)
    {
        item = null;
        var u = new Uri(link);
        var q = Query(u);
        item = new ServerItem
        {
            Type = "WG", IdOrUser = Uri.UnescapeDataString(u.UserInfo),
            Password = Q(q, "publickey", "public-key"),
            Address = u.Host, Port = PortOr(u, 51820),
            Transport = "udp", Tls = "-", Remarks = Frag(u), SubGroup = "Import"
        };
        return !string.IsNullOrWhiteSpace(item.Address);
    }

    public static string BuildShareLink(ServerItem s)
    {
        var name = Uri.EscapeDataString(s.Remarks ?? "");
        switch (s.Type)
        {
            case "VLESS":
                return $"vless://{s.IdOrUser}@{s.Address}:{s.Port}?security={s.Tls}&encryption=none"
                    + (s.Flow != "" ? $"&flow={s.Flow}" : "")
                    + $"&type={s.Transport}"
                    + (s.Sni != "" ? $"&sni={s.Sni}" : "")
                    + (s.Fingerprint != "" ? $"&fp={s.Fingerprint}" : "")
                    + (s.PublicKey != "" ? $"&pbk={s.PublicKey}" : "")
                    + (s.ShortId != "" ? $"&sid={s.ShortId}" : "")
                    + (s.Path != "" ? (s.Transport == "grpc"
                        ? $"&serviceName={Uri.EscapeDataString(s.Path.TrimStart('/'))}"
                        : $"&path={Uri.EscapeDataString(s.Path)}") : "")
                    + (s.Host != "" ? $"&host={s.Host}" : "")
                    + $"#{name}";
            case "VMess":
            {
                var o = new
                {
                    v = "2", ps = s.Remarks, add = s.Address, port = s.Port.ToString(),
                    id = s.IdOrUser, aid = "0", scy = s.Security == "" ? "auto" : s.Security,
                    net = s.Transport, type = "none", host = s.Host, path = s.Path,
                    tls = s.Tls == "tls" ? "tls" : ""
                };
                return "vmess://" + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(o)));
            }
            case "Trojan":
                return $"trojan://{Uri.EscapeDataString(s.Password)}@{s.Address}:{s.Port}?security={s.Tls}&type={s.Transport}"
                    + (s.Sni != "" ? $"&sni={s.Sni}" : "") + $"#{name}";
            case "SS":
            {
                var up = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{s.Security}:{s.Password}"));
                return $"ss://{up}@{s.Address}:{s.Port}#{name}";
            }
            case "HY2":
                return $"hysteria2://{Uri.EscapeDataString(s.Password)}@{s.Address}:{s.Port}?sni={(s.Host != "" ? s.Host : s.Address)}#{name}";
            case "TUIC":
                return $"tuic://{s.IdOrUser}:{Uri.EscapeDataString(s.Password)}@{s.Address}:{s.Port}?sni={(s.Host != "" ? s.Host : s.Address)}#{name}";
            case "WG":
                return $"wireguard://{s.IdOrUser}@{s.Address}:{s.Port}?publickey={s.Password}#{name}";
            case "Socks":
                return $"socks://{Uri.EscapeDataString(s.IdOrUser)}:{Uri.EscapeDataString(s.Password)}@{s.Address}:{s.Port}#{name}";
            case "HTTP":
                return $"http://{Uri.EscapeDataString(s.IdOrUser)}:{Uri.EscapeDataString(s.Password)}@{s.Address}:{s.Port}#{name}";
            default:
                return "";
        }
    }
}
