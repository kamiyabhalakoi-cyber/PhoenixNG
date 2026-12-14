using System.Text.Json;

namespace PhoenixNG.Core;

/// <summary>Reads REAL live traffic from sing-box / mihomo clash-api (/traffic SSE).
/// Values are bytes per tick (~1s); the UI accumulates them.</summary>
public sealed class TrafficService : IDisposable
{
    readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    CancellationTokenSource? _cts;

    public event Action<long, long>? OnTraffic;

    public void Start(string baseUrl = "http://127.0.0.1:19090")
    {
        Stop();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        Task.Run(async () =>
        {
            try
            {
                using var res = await _http.GetAsync(baseUrl.TrimEnd('/') + "/traffic",
                    HttpCompletionOption.ResponseHeadersRead, ct);
                res.EnsureSuccessStatusCode();
                using var s = await res.Content.ReadAsStreamAsync(ct);
                using var r = new StreamReader(s);
                while (!ct.IsCancellationRequested)
                {
                    var line = await r.ReadLineAsync(ct);
                    if (line == null) break;
                    line = line.Trim();
                    if (!line.StartsWith("data:")) continue;
                    try
                    {
                        using var d = JsonDocument.Parse(line.Substring(5));
                        long up = d.RootElement.GetProperty("up").GetInt64();
                        long dn = d.RootElement.GetProperty("down").GetInt64();
                        OnTraffic?.Invoke(up, dn);
                    }
                    catch { }
                }
            }
            catch { }
        }, ct);
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { }
        _cts = null;
    }

    public void Dispose() => Stop();
}
