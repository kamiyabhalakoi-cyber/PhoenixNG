using System.Text;

namespace PhoenixNG.Core;

/// <summary>Generates a real Mihomo (Clash-Meta) config.yaml for one active server.</summary>
public static class MihomoConfig
{
    public static string Generate(ServerItem s, AppConfig c)
    {
        var b = new StringBuilder();
        b.AppendLine("mixed-port: " + c.MixedPort);
        b.AppendLine("allow-lan: " + (c.AllowLan ? "true" : "false"));
        b.AppendLine("log-level: " + Or(c.LogLevel, "warning"));
        b.AppendLine("ipv6: false");
        b.AppendLine("external-controller: 127.0.0.1:19090");
        b.AppendLine("dns:");
        b.AppendLine("  enable: true");
        b.AppendLine("  ipv6: false");
        b.AppendLine("  nameserver:");
        foreach (var ns in SplitNs(c.DnsServers)) b.AppendLine("    - " + ns);
        if (c.TunEnabled)
        {
            b.AppendLine("tun:");
            b.AppendLine("  enable: true");
            b.AppendLine("  stack: " + Or(c.TunStack, "system"));
            b.AppendLine("  mtu: " + (c.TunMtu > 0 ? c.TunMtu : 9000));
            b.AppendLine("  auto-route: true");
            b.AppendLine("  auto-detect-interface: true");
        }
        b.AppendLine("proxies:");
        ProxyYaml(b, s);
        b.AppendLine("proxy-groups:");
        b.AppendLine("  - name: PROXY");
        b.AppendLine("    type: select");
        b.AppendLine("    proxies: [P, DIRECT]");
        b.AppendLine("rules:");
        foreach (var r in c.Rules)
        {
            if (!r.Enabled || string.IsNullOrWhiteSpace(r.Value)) continue;
            string act = r.Action == "direct" ? "DIRECT" : (r.Action == "block" ? "REJECT" : "PROXY");
            string v = r.Value.Trim();
            if (v.StartsWith("geosite:", StringComparison.OrdinalIgnoreCase))
                b.AppendLine("  - GEOSITE," + v.Substring(8) + "," + act);
            else if (v.StartsWith("geoip:", StringComparison.OrdinalIgnoreCase))
                b.AppendLine("  - GEOIP," + v.Substring(6) + "," + act);
            else if (r.Kind == "ip") b.AppendLine("  - IP-CIDR," + v + "," + act);
            else if (r.Kind == "port") b.AppendLine("  - DST-PORT," + v + "," + act);
            else if (r.Kind == "protocol") { /* mihomo has no generic protocol rule */ }
            else b.AppendLine("  - DOMAIN-SUFFIX," + v + "," + act);
        }
        if (c.RouteMode == RouteMode.Whitelist)
        {
            b.AppendLine("  - GEOIP,CN,DIRECT");
            b.AppendLine("  - GEOSITE,CN,DIRECT");
        }
        else if (c.RouteMode == RouteMode.Blacklist)
        {
            b.AppendLine("  - GEOSITE,category-ads,REJECT");
        }
        b.AppendLine("  - MATCH,PROXY");
        return b.ToString();
    }

    static string Or(string? v, string d) => string.IsNullOrEmpty(v) ? d : v;
    static string Y(string? s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    static List<string> SplitNs(string? s)
    {
        var list = new List<string>();
        foreach (var p in (s ?? "8.8.8.8").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            list.Add(p.Trim());
        if (list.Count == 0) list.Add("8.8.8.8");
        return list;
    }

    static string NetOf(ServerItem s) => (s.Transport ?? "tcp").ToLowerInvariant() switch
    {
        "h2" => "h2",
        "grpc" => "grpc",
        "ws" => "ws",
        "http" => "http",
        _ => "tcp"
    };

    static void BeginDict(StringBuilder b, string type, ServerItem s)
    {
        b.AppendLine("  - name: P");
        b.AppendLine("    type: " + type);
        b.AppendLine("    server: " + Y(s.Address));
        b.AppendLine("    port: " + s.Port);
    }

    static void NetTls(StringBuilder b, ServerItem s, bool tls, bool reality, string sni)
    {
        string net = NetOf(s);
        if (s.Type is "VMess" or "VLESS" or "Trojan") b.AppendLine("    network: " + net);
        if (net == "ws")
        {
            b.AppendLine("    ws-opts:");
            b.AppendLine("      path: " + Y(string.IsNullOrEmpty(s.Path) ? "/" : s.Path));
            b.AppendLine("      headers: {Host: " + Y(string.IsNullOrEmpty(s.Host) ? s.Address : s.Host) + "}");
        }
        else if (net == "grpc")
        {
            b.AppendLine("    grpc-opts:");
            b.AppendLine("      grpc-service-name: " + Y((s.Path ?? "").TrimStart('/')));
        }
        if (tls) b.AppendLine("    tls: true");
        if (reality)
        {
            b.AppendLine("    reality-opts:");
            b.AppendLine("      public-key: " + Y(s.PublicKey));
            b.AppendLine("      short-id: " + Y(s.ShortId));
        }
        if (tls || reality)
        {
            b.AppendLine("    sni: " + Y(sni));
            b.AppendLine("    client-fingerprint: " + Y(Or(s.Fingerprint, "chrome")));
            if (s.Alpn != "") b.AppendLine("    alpn: [" + s.Alpn + "]");
            b.AppendLine("    skip-cert-verify: false");
        }
    }

    static void ProxyYaml(StringBuilder b, ServerItem s)
    {
        bool tls = (s.Tls ?? "none").ToLowerInvariant() is "tls" or "reality";
        bool reality = (s.Tls ?? "").ToLowerInvariant() == "reality";
        string sni = !string.IsNullOrEmpty(s.Sni) ? s.Sni : (!string.IsNullOrEmpty(s.Host) ? s.Host : s.Address);
        switch (s.Type)
        {
            case "SS":
                b.AppendLine("  - {name: P, type: ss, server: " + Y(s.Address) + ", port: " + s.Port
                    + ", cipher: " + Y(Or(s.Security, "aes-256-gcm")) + ", password: " + Y(s.Password) + "}");
                break;
            case "VMess":
                BeginDict(b, "vmess", s);
                b.AppendLine("    uuid: " + Y(s.IdOrUser) + ", alterId: 0, cipher: " + Y(Or(s.Security, "auto")) + "");
                NetTls(b, s, tls, reality, sni);
                break;
            case "VLESS":
                BeginDict(b, "vless", s);
                b.AppendLine("    uuid: " + Y(s.IdOrUser));
                if (s.Flow != "") b.AppendLine("    flow: " + s.Flow);
                NetTls(b, s, tls, reality, sni);
                break;
            case "Trojan":
                BeginDict(b, "trojan", s);
                b.AppendLine("    password: " + Y(s.Password));
                NetTls(b, s, tls, reality, sni);
                break;
            case "TUIC":
                BeginDict(b, "tuic", s);
                b.AppendLine("    uuid: " + Y(s.IdOrUser));
                b.AppendLine("    password: " + Y(s.Password));
                b.AppendLine("    sni: " + Y(sni));
                b.AppendLine("    udp: true");
                break;
            case "HY2":
                BeginDict(b, "hysteria2", s);
                b.AppendLine("    password: " + Y(s.Password));
                b.AppendLine("    sni: " + Y(sni));
                if (s.Obfs != "")
                {
                    b.AppendLine("    obfs: salam");
                    b.AppendLine("    obfs-password: " + Y(s.Obfs));
                }
                break;
            case "WG":
                BeginDict(b, "wireguard", s);
                b.AppendLine("    private-key: " + Y(s.IdOrUser));
                b.AppendLine("    ip: 172.16.0.2/32");
                b.AppendLine("    peers:");
                b.AppendLine("      - server: " + Y(s.Address));
                b.AppendLine("        port: " + s.Port);
                b.AppendLine("        public-key: " + Y(s.Password));
                b.AppendLine("        allowed-ips: [0.0.0.0/0]");
                break;
            case "Socks":
                BeginDict(b, "socks5", s);
                if (s.IdOrUser != "")
                {
                    b.AppendLine("    username: " + Y(s.IdOrUser));
                    b.AppendLine("    password: " + Y(s.Password));
                }
                if (tls) { b.AppendLine("    tls: true"); b.AppendLine("    sni: " + Y(sni)); }
                break;
            case "HTTP":
                BeginDict(b, "http", s);
                if (s.IdOrUser != "")
                {
                    b.AppendLine("    username: " + Y(s.IdOrUser));
                    b.AppendLine("    password: " + Y(s.Password));
                }
                if (tls) { b.AppendLine("    tls: true"); b.AppendLine("    sni: " + Y(sni)); }
                break;
            default:
                throw new NotSupportedException("Unsupported type for mihomo: " + s.Type);
        }
    }
}
