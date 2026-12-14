using System.IO.Compression;
using System.Text.Json;

namespace PhoenixNG.Core;

/// <summary>Downloads the latest official core binaries from GitHub releases.</summary>
public static class CoreDownloader
{
    public static async Task<string> DownloadAsync(CoreType type, IProgress<string>? log = null, CancellationToken ct = default)
    {
        string repo = type switch
        {
            CoreType.Xray => "XTLS/Xray-core",
            CoreType.SingBox => "SagerNet/sing-box",
            _ => "MetaCubeX/mihomo"
        };
        string match = type == CoreType.Xray ? "windows-64" : "windows-amd64";
        string outExe = type switch
        {
            CoreType.Xray => "xray.exe",
            CoreType.SingBox => "sing-box.exe",
            _ => "mihomo.exe"
        };

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "PhoenixNG/1.0");
        log?.Report("Resolving latest " + repo + " ...");
        var api = await http.GetStringAsync("https://api.github.com/repos/" + repo + "/releases/latest", ct);
        string? url = null;
        using (var doc = JsonDocument.Parse(api))
        {
            foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
            {
                var name = a.GetProperty("name").GetString() ?? "";
                if (name.Contains(match, StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    url = a.GetProperty("browser_download_url").GetString();
                    break;
                }
            }
        }
        if (url == null) throw new Exception("Windows asset not found for " + repo);

        Directory.CreateDirectory(Store.BinDir);
        var zip = Path.Combine(Store.BinDir, "core-tmp.zip");
        log?.Report("Downloading " + url);
        using (var r = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            r.EnsureSuccessStatusCode();
            await using var fs = File.Create(zip);
            await r.Content.CopyToAsync(fs, ct);
        }
        log?.Report("Extracting ...");
        ZipFile.ExtractToDirectory(zip, Store.BinDir, true);
        try { File.Delete(zip); } catch { }

        var exe = Directory.GetFiles(Store.BinDir, outExe, SearchOption.AllDirectories).FirstOrDefault()
            ?? throw new Exception(outExe + " not found in archive");
        var dest = Path.Combine(Store.BinDir, outExe);
        if (!string.Equals(exe, dest, StringComparison.OrdinalIgnoreCase))
            File.Copy(exe, dest, true);
        log?.Report("Ready: " + dest);
        return dest;
    }
}
