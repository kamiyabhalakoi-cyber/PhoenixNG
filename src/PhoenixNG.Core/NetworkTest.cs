using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace PhoenixNG.Core;

public static class NetworkTest
{
    /// <summary>Real TCP handshake latency. Returns ms or -1 on failure.</summary>
    public static async Task<int> TcpPingAsync(string host, int port, int timeoutMs = 3000)
    {
        try
        {
            using var c = new TcpClient();
            var sw = Stopwatch.StartNew();
            using var cts = new CancellationTokenSource(timeoutMs);
            await c.ConnectAsync(host, port, cts.Token);
            sw.Stop();
            return (int)sw.ElapsedMilliseconds;
        }
        catch { return -1; }
    }

    /// <summary>Real download speed test through a local proxy. Returns MB/s or -1 on failure.</summary>
    public static async Task<double> SpeedTestAsync(string proxyUrl, int maxMB = 8, int timeoutSec = 15)
    {
        try
        {
            var h = new HttpClientHandler { Proxy = new WebProxy(proxyUrl), UseProxy = true };
            using var http = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(timeoutSec) };
            using var res = await http.GetAsync("https://speed.cloudflare.com/__down?bytes=" + maxMB * 1024 * 1024,
                HttpCompletionOption.ResponseHeadersRead);
            res.EnsureSuccessStatusCode();
            using var s = await res.Content.ReadAsStreamAsync();
            var buf = new byte[81920];
            long total = 0;
            var sw = Stopwatch.StartNew();
            int n;
            while ((n = await s.ReadAsync(buf)) > 0)
            {
                total += n;
                if (sw.Elapsed.TotalSeconds > timeoutSec) break;
            }
            sw.Stop();
            if (sw.Elapsed.TotalSeconds < 0.2) return -1;
            return total / 1048576.0 / sw.Elapsed.TotalSeconds;
        }
        catch { return -1; }
    }
}
