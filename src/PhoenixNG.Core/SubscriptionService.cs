using System.Text;

namespace PhoenixNG.Core;

public sealed class SubscriptionService
{
    readonly HttpClient _http;

    public SubscriptionService(HttpClient? http = null)
    {
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        if (!_http.DefaultRequestHeaders.Contains("User-Agent"))
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "PhoenixNG/1.0");
    }

    public async Task<(bool ok, string message, List<ServerItem> items)> UpdateAsync(string url, string group, CancellationToken ct = default)
    {
        try
        {
            using var res = await _http.GetAsync(url, ct);
            if (!res.IsSuccessStatusCode)
                return (false, "HTTP " + (int)res.StatusCode, new List<ServerItem>());
            var text = await res.Content.ReadAsStringAsync(ct);
            var items = ParseContent(text, group);
            return (true, items.Count + " nodes", items);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, new List<ServerItem>());
        }
    }

    public static List<ServerItem> ParseContent(string content, string group)
    {
        var list = new List<ServerItem>();
        if (string.IsNullOrWhiteSpace(content)) return list;
        content = content.Trim();
        if (!content.Contains("://"))
        {
            try { content = Encoding.UTF8.GetString(Convert.FromBase64String(FixB64(content))); }
            catch { return list; }
        }
        foreach (var raw in content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (LinkParser.TryParse(line, out var it) && it != null)
            {
                it.SubGroup = group;
                list.Add(it);
            }
        }
        return list;
    }

    static string FixB64(string s)
    {
        s = new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
        s = s.Replace('-', '+').Replace('_', '/');
        int pad = s.Length % 4;
        if (pad > 0) s += new string('=', 4 - pad);
        return s;
    }
}
