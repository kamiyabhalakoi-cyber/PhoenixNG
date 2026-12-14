using System.Text.Json;

namespace PhoenixNG.Core;

public static class Store
{
    public static string DataDir { get; } = GetDataDir();
    public static string ConfigPath => Path.Combine(DataDir, "config.json");
    public static string BinDir => Path.Combine(AppContext.BaseDirectory, "bin");

    static string GetDataDir()
    {
        try
        {
            var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PhoenixNG");
            Directory.CreateDirectory(p);
            return p;
        }
        catch
        {
            var p = Path.Combine(AppContext.BaseDirectory, "data");
            Directory.CreateDirectory(p);
            return p;
        }
    }

    static readonly JsonSerializerOptions Opt = new(JsonSerializerOptions.Default) { WriteIndented = true };

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var c = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath), Opt);
                if (c != null)
                {
                    c.Servers ??= new();
                    c.Subs ??= new();
                    c.Rules ??= new();
                    return c;
                }
            }
        }
        catch { }
        var d = Seed();
        Save(d);
        return d;
    }

    public static void Save(AppConfig c)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(c, Opt));
        }
        catch { }
    }

    public static AppConfig Clone(AppConfig c)
        => JsonSerializer.Deserialize<AppConfig>(JsonSerializer.Serialize(c, Opt), Opt) ?? new AppConfig();

    static AppConfig Seed()
    {
        var c = new AppConfig();
        c.Rules.Add(new RouteRule { Value = "geosite:google", Kind = "domain", Action = "proxy" });
        c.Rules.Add(new RouteRule { Value = "geosite:cn", Kind = "domain", Action = "direct" });
        c.Rules.Add(new RouteRule { Value = "geoip:private", Kind = "ip", Action = "direct" });
        c.Rules.Add(new RouteRule { Value = "geosite:category-ads", Kind = "domain", Action = "block" });
        return c;
    }
}
