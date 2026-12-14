using System.Text.Json;
using System.Text.Json.Nodes;

namespace PhoenixNG.Core;

/// <summary>Generates a real Xray config.json for one active server.</summary>
public static class XrayConfig
{
    public static string Generate(ServerItem s, AppConfig c)
    {
        if (s.Type is "HY2" or "TUIC" or "WG")
            throw new NotSupportedException(s.Type + " is not supported by Xray core. Switch Core to sing-box in Settings.");
        var proxy = s.Type switch
        {
            "VLESS" => VlessOut(s),
            "VMess" => VmessOut(s),
            "Trojan" => TrojanOut(s),
            "SS" => SsOut(s),
            "Socks" => SimpleOut("socks", s),
            "HTTP" => SimpleOut("http", s),
            _ => throw new NotSupportedException("Unsupported type for Xray: " + s.Type)
        };
        proxy["tag"] = "proxy";
        if (c.Mux && s.Type is "VLESS" or "VMess" or "Trojan" or "SS" or "Socks")
            proxy["mux"] = new JsonObject { ["enabled"] = true, ["concurrency"] = 8 };
        var cfg = new JsonObject
        {
            ["log"] = new JsonObject { ["loglevel"] = string.IsNullOrEmpty(c.LogLevel) ? "warning" : c.LogLevel },
            ["inbounds"] = new JsonArray { MixedIn(c), HttpIn(c) },
            ["outbounds"] = new JsonArray
            {
                proxy,
                new JsonObject { ["protocol"] = "freedom", ["tag"] = "direct" },
                new JsonObject { ["protocol"] = "blackhole", ["tag"] = "block" }
            },
            ["routing"] = Routing(c),
            ["dns"] = Dns(c)
        };
        return cfg.ToJsonString(new JsonSerializerOptions(JsonSerializerOptions.Default) { WriteIndented = true });
    }

    static string First(string? a, string b) => string.IsNullOrEmpty(a) ? b : a;

    static JsonObject MixedIn(AppConfig c) => new JsonObject
    {
        ["tag"] = "mixed-in",
        ["protocol"] = "mixed",
        ["listen"] = c.AllowLan ? "0.0.0.0" : "127.0.0.1",
        ["port"] = c.MixedPort,
        ["sniffing"] = new JsonObject
        {
            ["enabled"] = c.Sniffing,
            ["destOverride"] = new JsonArray("http", "tls")
        }
    };

    static JsonObject HttpIn(AppConfig c) => new JsonObject
    {
        ["tag"] = "http-in",
        ["protocol"] = "http",
        ["listen"] = c.AllowLan ? "0.0.0.0" : "127.0.0.1",
        ["port"] = c.HttpPort
    };

    static JsonObject Stream(ServerItem s)
    {
        string net = (s.Transport ?? "tcp").ToLowerInvariant();
        if (net == "h2") net = "http";
        string sec = (s.Tls ?? "none").ToLowerInvariant();
        var o = new JsonObject { ["network"] = net, ["security"] = sec };
        string host = First(s.Host, s.Address);
        string sni = First(First(s.Sni, s.Host), s.Address);
        if (net == "ws")
            o["wsSettings"] = new JsonObject
            {
                ["path"] = string.IsNullOrEmpty(s.Path) ? "/" : s.Path,
                ["headers"] = new JsonObject { ["Host"] = host }
            };
        else if (net == "grpc")
            o["grpcSettings"] = new JsonObject { ["serviceName"] = (s.Path ?? "").TrimStart('/') };
        else if (net == "http")
            o["httpSettings"] = new JsonObject
            {
                ["path"] = string.IsNullOrEmpty(s.Path) ? "/" : s.Path,
                ["host"] = new JsonArray(host)
            };
        else if (net == "quic")
            o["quicSettings"] = new JsonObject { ["security"] = "none" };
        else if (net == "kcp")
            o["kcpSettings"] = new JsonObject { };
        if (sec == "tls")
        {
            var tls = new JsonObject
            {
                ["serverName"] = sni,
                ["fingerprint"] = string.IsNullOrEmpty(s.Fingerprint) ? "chrome" : s.Fingerprint,
                ["allowInsecure"] = false
            };
            if (!string.IsNullOrWhiteSpace(s.Alpn))
            {
                var arr = new JsonArray();
                foreach (var a in s.Alpn.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    arr.Add(a.Trim());
                tls["alpn"] = arr;
            }
            o["tlsSettings"] = tls;
        }
        else if (sec == "reality")
        {
            o["realitySettings"] = new JsonObject
            {
                ["serverName"] = sni,
                ["fingerprint"] = string.IsNullOrEmpty(s.Fingerprint) ? "chrome" : s.Fingerprint,
                ["publicKey"] = s.PublicKey ?? "",
                ["shortId"] = s.ShortId ?? "",
                ["spiderX"] = ""
            };
        }
        return o;
    }

    static JsonObject VlessOut(ServerItem s)
    {
        var user = new JsonObject { ["id"] = s.IdOrUser, ["encryption"] = "none" };
        if (!string.IsNullOrEmpty(s.Flow)) user["flow"] = s.Flow;
        return new JsonObject
        {
            ["protocol"] = "vless",
            ["settings"] = new JsonObject
            {
                ["vnext"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["address"] = s.Address,
                        ["port"] = s.Port,
                        ["users"] = new JsonArray { user }
                    }
                }
            },
            ["streamSettings"] = Stream(s)
        };
    }

    static JsonObject VmessOut(ServerItem s)
    {
        return new JsonObject
        {
            ["protocol"] = "vmess",
            ["settings"] = new JsonObject
            {
                ["vnext"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["address"] = s.Address,
                        ["port"] = s.Port,
                        ["users"] = new JsonArray
                        {
                            new JsonObject
                            {
                                ["id"] = s.IdOrUser,
                                ["alterId"] = 0,
                                ["security"] = string.IsNullOrEmpty(s.Security) ? "auto" : s.Security
                            }
                        }
                    }
                }
            },
            ["streamSettings"] = Stream(s)
        };
    }

    static JsonObject TrojanOut(ServerItem s) => new JsonObject
    {
        ["protocol"] = "trojan",
        ["settings"] = new JsonObject
        {
            ["servers"] = new JsonArray
            {
                new JsonObject { ["address"] = s.Address, ["port"] = s.Port, ["password"] = s.Password }
            }
        },
        ["streamSettings"] = Stream(s)
    };

    static JsonObject SsOut(ServerItem s) => new JsonObject
    {
        ["protocol"] = "shadowsocks",
        ["settings"] = new JsonObject
        {
            ["servers"] = new JsonArray
            {
                new JsonObject
                {
                    ["address"] = s.Address,
                    ["port"] = s.Port,
                    ["method"] = s.Security,
                    ["password"] = s.Password
                }
            }
        }
    };

    static JsonObject SimpleOut(string proto, ServerItem s)
    {
        var srv = new JsonObject { ["address"] = s.Address, ["port"] = s.Port };
        if (!string.IsNullOrEmpty(s.IdOrUser))
            srv["users"] = new JsonArray { new JsonObject { ["user"] = s.IdOrUser, ["pass"] = s.Password ?? "" } };
        return new JsonObject
        {
            ["protocol"] = proto,
            ["settings"] = new JsonObject { ["servers"] = new JsonArray { srv } }
        };
    }

    static JsonObject Routing(AppConfig c)
    {
        var rules = new JsonArray();
        if (c.RouteMode == RouteMode.Whitelist)
        {
            rules.Add(new JsonObject { ["type"] = "field", ["domain"] = new JsonArray("geosite:cn"), ["outboundTag"] = "direct" });
            rules.Add(new JsonObject { ["type"] = "field", ["ip"] = new JsonArray("geoip:cn", "geoip:private"), ["outboundTag"] = "direct" });
        }
        else if (c.RouteMode == RouteMode.Blacklist)
        {
            rules.Add(new JsonObject { ["type"] = "field", ["domain"] = new JsonArray("geosite:category-ads"), ["outboundTag"] = "block" });
        }
        foreach (var r in c.Rules)
        {
            if (!r.Enabled || string.IsNullOrWhiteSpace(r.Value)) continue;
            string tag = r.Action == "direct" ? "direct" : (r.Action == "block" ? "block" : "proxy");
            var rule = new JsonObject { ["type"] = "field", ["outboundTag"] = tag };
            if (r.Kind == "ip") rule["ip"] = new JsonArray(r.Value.Trim());
            else if (r.Kind == "port") rule["port"] = r.Value.Trim();
            else if (r.Kind == "protocol") rule["protocol"] = new JsonArray(r.Value.Trim());
            else rule["domain"] = new JsonArray(r.Value.Trim());
            rules.Add(rule);
        }
        return new JsonObject { ["domainStrategy"] = "IPIfNonMatch", ["rules"] = rules };
    }

    static JsonObject Dns(AppConfig c)
    {
        var arr = new JsonArray();
        foreach (var p in (c.DnsServers ?? "8.8.8.8").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            arr.Add(p.Trim());
        if (arr.Count == 0) arr.Add("8.8.8.8");
        return new JsonObject { ["servers"] = arr };
    }
}
