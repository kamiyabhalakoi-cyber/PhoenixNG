namespace PhoenixNG.Core;

public sealed record LogLine(DateTime Time, string Level, string Message);

public static class Logger
{
    public static event Action<LogLine>? OnLine;

    static string _level = "warning";
    static readonly object _lock = new();

    public static void SetLevel(string? l) => _level = (l ?? "warning").ToLowerInvariant();

    static int Rank(string l) => l switch
    {
        "debug" => 0,
        "info" => 1,
        "warning" => 2,
        "error" => 3,
        _ => 2
    };

    public static void Log(string level, string msg)
    {
        var line = new LogLine(DateTime.Now, level, msg);
        try { OnLine?.Invoke(line); } catch { }
        if (Rank(level) < Rank(_level)) return;
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Store.DataDir);
                File.AppendAllText(Path.Combine(Store.DataDir, "app.log"),
                    $"[{line.Time:yyyy-MM-dd HH:mm:ss}] [{level}] {msg}{Environment.NewLine}");
            }
        }
        catch { }
    }

    public static void Debug(string m) => Log("debug", m);
    public static void Info(string m) => Log("info", m);
    public static void Warn(string m) => Log("warning", m);
    public static void Error(string m) => Log("error", m);
}
