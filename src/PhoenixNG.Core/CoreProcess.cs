using System.Diagnostics;

namespace PhoenixNG.Core;

/// <summary>Starts/stops the real proxy core (xray / sing-box / mihomo) as a child process.</summary>
public sealed class CoreProcess : IDisposable
{
    readonly CoreType _type;
    readonly string _exe;
    readonly string _dir;
    Process? _p;

    public event Action<string>? OnLog;
    public bool IsRunning => _p is { HasExited: false };

    public CoreProcess(CoreType type, string? overridePath = null)
    {
        _type = type;
        _dir = Store.BinDir;
        _exe = string.IsNullOrWhiteSpace(overridePath) ? DefaultExe(type) : overridePath;
    }

    public static string DefaultExe(CoreType t) => Path.Combine(Store.BinDir, t switch
    {
        CoreType.Xray => "xray.exe",
        CoreType.SingBox => "sing-box.exe",
        _ => "mihomo.exe"
    });

    public static string ConfigFile(CoreType t) => t == CoreType.Mihomo ? "config.yaml" : "config.json";

    public void EnsurePresent()
    {
        if (!File.Exists(_exe))
            throw new FileNotFoundException("Core not found: " + _exe + ". Open Settings > Core > Download, or run scripts/download-cores.ps1.");
    }

    public void WriteConfig(string text)
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, ConfigFile(_type)), text);
    }

    public void Start()
    {
        EnsurePresent();
        Stop();
        var psi = new ProcessStartInfo
        {
            FileName = _exe,
            WorkingDirectory = _dir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add(_type == CoreType.Mihomo ? "-f" : "-c");
        psi.ArgumentList.Add(ConfigFile(_type));
        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) OnLog?.Invoke(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) OnLog?.Invoke(e.Data); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        _p = p;
    }

    public void Stop()
    {
        try
        {
            if (_p is { HasExited: false })
            {
                _p.Kill(true);
                _p.WaitForExit(2000);
            }
        }
        catch { }
        try { _p?.Dispose(); } catch { }
        _p = null;
    }

    public void Dispose() => Stop();
}
