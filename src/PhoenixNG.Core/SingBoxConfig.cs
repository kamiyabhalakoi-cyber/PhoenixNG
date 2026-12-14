using System.Text.Json;
using System.Text.Json.Nodes;

namespace PhoenixNG.Core;

/// <summary>Generates a real sing-box config.json (supports ALL protocols incl. HY2/TUIC/WG + TUN + clash-api for live traffic).</summary>
public static class SingBoxConfig
{
    public static string GenerateFull(ServerItem s, AppConfig c)
    {
        var cfg = new JsonObject
        {
            ["log"] = new JsonObject { ["level"] = string.IsNullOrEmpty(c.LogLevel) ? "warning" : c.LogLevel },
            ["dns"] = new JsonObject
            {
                ["servers"] = DnsServers(c),
                ["strategy"] = "prefer_ipv4"
            },
            ["inbounds"] = Inbounds(c),
            ["outbounds"] = new JsonArray
            {
                Outbound(s),
                new JsonObject { ["type"] = "direct", ["tag"] = "direct" },
                new JsonObject { ["type"] = "block", ["tag"] = "block" }
            },
            ["route"] = new JsonObject
            {
                ["rules"] = RouteRules(c),
                ["final"] = "proxy"
            },
            ["experimental"] = new JsonObject
            {
                ["clash_api"] = new JsonObject { ["external_controller"] = "127.0.0.1:19090" }
            }
        };
        return cfg.ToJsonString(new JsonSerializerOptions(JsonSerializerOptions.Default) { WriteIndented = true });
    }

    static JsonArray DnsServers(AppConfig c)
    {
        var arr = new JsonArray();
        foreach (var p in (c.DnsServers ?? "8.8.8.8").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            arr.Add(new JsonObject { ["tag"] = "dns-" + arr.Count, ["address"] = p.Trim() });
        if (arr.Count == 0) arr.Add(new JsonObject { ["tag"] = "dns-0", ["address"] = "8.8.8.8" });
        return arr;
    }

    static JsonArray Inbounds(AppConfig c)
    {
        string listen = c.AllowLan ? "0.0.0.0" : "127.0.0.1";
        var arr = new JsonArray
        {
            new JsonObject { ["type"] = "mixed", ["tag"] = "mixed-in", ["listen"] = listen, ["listen_port"] = c.MixedPort, ["sniff"] = c.Sniffing },
            new JsonObject { ["type"] = "http", ["tag"] = "http-in", ["listen"] = listen, ["listen_port"] = c.HttpPort }
        };
        if (c.TunEnabled)
            arr.Add(new JsonObject
            {
                ["type"] = "tun",
                ["tag"] = "tun-in",
                ["stack"] = string.IsNullOrEmpty(c.TunStack) ? "system" : c.TunStack,
                ["mtu"] = c.TunMtu > 0 ? c.TunMtu : 9000,
                ["auto_route"] = true,
                ["sniff"] = c.Sniffing
            });
        return arr;
    }

    static JsonArray RouteRules(AppConfig c)
    {
        var arr = new JsonArray();
        if (c.RouteMode == RouteMode.Whitelist)
            arr.Add(new JsonObject
            {
                ["ip_cidr"] = new JsonArray("10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "::1/128", "fc00::/7"),
                ["outbound"] = "direct"
            });
        else if (c.RouteMode == RouteMode.Blacklist)
            arr.Add(new JsonObject { ["domain_keyword"] = new JsonArray("ads", "tracker"), ["outbound"] = "block" });
        foreach (var r in c.Rules)
        {
            if (!r.Enabled || string.IsNullOrWhiteSpace(r.Value)) continue;
            string tag = r.Action == "direct" ? "direct" : (r.Action == "block" ? "block" : "proxy");
            var rule = new JsonObject { ["outbound"] = tag };
            string v = r.Value.Trim();
            if (r.Kind == "ip") rule["ip_cidr"] = new JsonArray(v);
            else if (r.Kind == "port" && int.TryParse(v, out int p)) rule["port"] = new JsonArray(p);
            else if (r.Kind == "protocol") rule["protocol"] = new JsonArray(v);
            else rule["domain"] = new JsonArray(v);
            arr.Add(rule);
        }
        return arr;
    }

    static string First(string? a, string b) => string.IsNullOrEmpty(a) ? b : a;

    static JsonObject? TlsObj(ServerItem s)
    {
        string sec = (s.Tls ?? "none").ToLowerInvariant();
        if (sec == "none" || sec == "-") return null;
        string sni = First(First(s.Sni, s.Host), s.Address);
        var o = new JsonObject { ["enabled"] = true, ["server_name"] = sni, ["insecure"] = false };
        o["utls"] = new JsonObject { ["enabled"] = true, ["fingerprint"] = string.IsNullOrEmpty(s.Fingerprint) ? "chrome" : s.Fingerprint };
        if (!string.IsNullOrWhiteSpace(s.Alpn))
        {
            var arr = new JsonArray();
            foreach (var a in s.Alpn.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                arr.Add(a.Trim());
            o["alpn"] = arr;
        }
        if (sec == "reality")
            o["reality"] = new JsonObject { ["enabled"] = true, ["public_key"] = s.PublicKey ?? "", ["short_id"] = s.ShortId ?? "" };
        return o;
    }

    static JsonObject? TransportObj(ServerItem s)
    {
        string net = (s.Transport ?? "tcp").ToLowerInvariant();
        string host = First(s.Host, s.Address);
        if (net == "ws")
            return new JsonObject { ["type"] = "ws", ["path"] = string.IsNullOrEmpty(s.Path) ? "/" : s.Path, ["headers"] = new JsonObject { ["Host"] = host } };
        if (net == "grpc")
            return new JsonObject { ["type"] = "grpc", ["service_name"] = (s.Path ?? "").TrimStart('/') };
        if (net == "h2" || net == "http")
            return new JsonObject { ["type"] = "http", ["path"] = string.IsNullOrEmpty(s.Path) ? "/" : s.Path, ["headers"] = new JsonObject { ["Host"] = host } };
        if (net == "quic") return new JsonObject { ["type"] = "quic" };
        return null;
    }

    static void AddIf(JsonObject o, string key, JsonObject? v) { if (v != null) o[key] = v; }

    public static JsonObject Outbound(ServerItem s)
    {
        var o = new JsonObject { ["tag"] = "proxy" };
        switch (s.Type)
        {
            case "VLESS":
                o["type"] = "vless";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                o["uuid"] = s.IdOrUser;
                if (s.Flow != "") o["flow"] = s.Flow;
                AddIf(o, "tls", TlsObj(s));
                AddIf(o, "transport", TransportObj(s));
                break;
            case "VMess":
                o["type"] = "vmess";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                o["uuid"] = s.IdOrUser;
                o["security"] = string.IsNullOrEmpty(s.Security) ? "auto" : s.Security;
                o["alter_id"] = 0;
                AddIf(o, "tls", TlsObj(s));
                AddIf(o, "transport", TransportObj(s));
                break;
            case "Trojan":
                o["type"] = "trojan";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                o["password"] = s.Password;
                AddIf(o, "tls", TlsObj(s));
                AddIf(o, "transport", TransportObj(s));
                break;
            case "SS":
                o["type"] = "shadowsocks";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                o["method"] = s.Security;
                o["password"] = s.Password;
                break;
            case "Socks":
                o["type"] = "socks";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                if (s.IdOrUser != "") { o["username"] = s.IdOrUser; o["password"] = s.Password ?? ""; }
                break;
            case "HTTP":
                o["type"] = "http";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                if (s.IdOrUser != "") { o["username"] = s.IdOrUser; o["password"] = s.Password ?? ""; }
                if ((s.Tls ?? "none").ToLowerInvariant() == "tls") AddIf(o, "tls", TlsObj(s));
                break;
            case "HY2":
                o["type"] = "hysteria2";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                o["password"] = s.Password;
                if (s.Obfs != "") o["obfs"] = new JsonObject { ["type"] = "salam", ["password"] = s.Obfs };
                o["tls"] = new JsonObject
                {
                    ["enabled"] = true,
                    ["server_name"] = First(s.Host, s.Address),
                    ["insecure"] = false,
                    ["utls"] = new JsonObject { ["enabled"] = true, ["fingerprint"] = "chrome" }
                };
                break;
            case "TUIC":
                o["type"] = "tuic";
                o["server"] = s.Address;
                o["server_port"] = s.Port;
                o["uuid"] = s.IdOrUser;
                o["password"] = s.Password ?? "";
                o["congestion_control"] = "cubic";
                o["tls"] = new JsonObject { ["enabled"] = true, ["server_name"] = First(s.Host, s.Address), ["insecure"] = false };
                break;
            case "WG":
                o["type"] = "wireguard";
                o["private_key"] = s.IdOrUser;
                o["local_address"] = new JsonArray("172.16.0.2/32");
                o["peers"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["address"] = s.Address,
                        ["port"] = s.Port,
                        ["public_key"] = s.Password ?? "",
                        ["allowed_ips"] = new JsonArray("0.0.0.0/0")
                    }
                };
                break;
            default:
                throw new NotSupportedException("Unsupported type for sing-box: " + s.Type);
        }
        return o;
    }
}
