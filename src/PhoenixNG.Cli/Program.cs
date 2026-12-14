using PhoenixNG.Core;
using System.Text;

// Offline-safe backend self tests. Prints PASS/FAIL per test, exit code 0 when all pass.
int pass = 0, fail = 0;
void Check(string n, bool c)
{
    Console.WriteLine((c ? "PASS " : "FAIL ") + n);
    if (c) pass++; else fail++;
}

// 1. vmess link
var vmessJson = "{\"v\":\"2\",\"ps\":\"cli-test\",\"add\":\"1.2.3.4\",\"port\":\"443\",\"id\":\"11111111-2222-3333-4444-555555555555\",\"aid\":\"0\",\"scy\":\"auto\",\"net\":\"ws\",\"type\":\"none\",\"host\":\"ex.com\",\"path\":\"/p\",\"tls\":\"tls\"}";
var vmess = "vmess://" + Convert.ToBase64String(Encoding.UTF8.GetBytes(vmessJson));
Check("vmess parse",
    LinkParser.TryParse(vmess, out var v1) && v1 != null &&
    v1.Address == "1.2.3.4" && v1.Transport == "ws" && v1.Remarks == "cli-test");

// 2. vless reality link
var vless = "vless://11111111-2222-3333-4444-555555555555@ex.com:443?security=reality&encryption=none&pbk=PUBKEY123&fp=chrome&sid=SHORT1&type=tcp&flow=xtls-rprx-vision&sni=ex.com#MyVless";
ServerItem? v2 = null;
Check("vless parse",
    LinkParser.TryParse(vless, out v2) && v2 != null &&
    v2.PublicKey == "PUBKEY123" && v2.Flow == "xtls-rprx-vision" && v2.Remarks == "MyVless");

// 3. trojan + ss links
Check("trojan parse",
    LinkParser.TryParse("trojan://pass@ex.com:443?security=tls&sni=ex.com#T1", out _));
Check("ss parse",
    LinkParser.TryParse("ss://" + Convert.ToBase64String(Encoding.UTF8.GetBytes("aes-256-gcm:secret")) + "@ex.com:8388#S1",
        out var v4) && v4 != null && v4.Security == "aes-256-gcm");

// 4. subscription bundle (base64 of two links)
var bundle = Convert.ToBase64String(Encoding.UTF8.GetBytes(vmess + "\n" + vless));
var items = SubscriptionService.ParseContent(bundle, "G1");
Check("subscription bundle", items.Count == 2 && items[0].SubGroup == "G1");

// 5. xray config generation
var cfg = new AppConfig();
var xc = XrayConfig.Generate(v2!, cfg);
Check("xray config", xc.Contains("vnext") && xc.Contains("realitySettings"));
Directory.CreateDirectory("out");
File.WriteAllText("out/xray-config.json", xc);

// 6. sing-box config generation (hysteria2)
LinkParser.TryParse("hysteria2://pwd@ex.com:8443?sni=ex.com#H1", out var hy);
var sb = SingBoxConfig.GenerateFull(hy!, cfg);
Check("sing-box config", sb.Contains("hysteria2") && sb.Contains("clash_api"));
File.WriteAllText("out/singbox-config.json", sb);

// 7. mihomo config generation
var mh = MihomoConfig.Generate(v2!, cfg);
Check("mihomo config", mh.Contains("mixed-port") && mh.Contains("external-controller"));
File.WriteAllText("out/mihomo-config.yaml", mh);

// 8. tcp ping to closed localhost port must fail fast (no internet needed)
var ping = await NetworkTest.TcpPingAsync("127.0.0.1", 1, 1500);
Check("tcp ping fail-fast", ping == -1);

// 9. config save/load roundtrip
var tmp = Path.Combine(Path.GetTempPath(), "proxn-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tmp);
var testCfg = new AppConfig { Language = "en" };
testCfg.Servers.Add(v2!);
var json = System.Text.Json.JsonSerializer.Serialize(testCfg);
File.WriteAllText(Path.Combine(tmp, "c.json"), json);
var back = System.Text.Json.JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(Path.Combine(tmp, "c.json")));
Check("store roundtrip", back != null && back.Servers.Count == 1 && back.Language == "en");

Console.WriteLine("--- " + pass + " passed, " + fail + " failed ---");
return fail == 0 ? 0 : 1;
