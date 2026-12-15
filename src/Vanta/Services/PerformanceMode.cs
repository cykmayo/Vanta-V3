using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Vanta.Services;

/// <summary>
/// Gives Roblox first claim on the PC: switches to the High performance power plan, raises
/// Roblox's priority and lowers browsers and other background apps. Turning it off puts
/// every change back exactly as it was.
/// </summary>
internal sealed class PerformanceMode
{
    private const string HighPerformancePlan = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

    private static readonly string[] BackgroundApps =
    {
        "chrome", "msedge", "firefox", "opera", "brave", "Spotify", "OneDrive", "Teams", "ms-teams",
    };

    private readonly Dictionary<int, ProcessPriorityClass> _changed = new();
    private string? _previousPlan;
    private string _planNote = "";

    public bool On { get; private set; }

    public string Enable()
    {
        if (On) return Status;
        On = true;

        _previousPlan = ActivePlan();
        bool switched = RunPowercfg($"/setactive {HighPerformancePlan}", out _) == 0;
        _planNote = switched
            ? "High performance power plan on"
            : "this PC has no High performance power plan, so the plan was left as it is";

        Tick();
        return Status;
    }

    /// <summary>Called every second while on, to catch apps that start later.</summary>
    public void Tick()
    {
        if (!On) return;
        foreach (var p in Process.GetProcessesByName(Roblox.PlayerProcess)) Adjust(p, ProcessPriorityClass.High);
        foreach (var name in BackgroundApps)
            foreach (var p in Process.GetProcessesByName(name)) Adjust(p, ProcessPriorityClass.BelowNormal);
    }

    private void Adjust(Process process, ProcessPriorityClass target)
    {
        using (process)
        {
            try
            {
                if (_changed.ContainsKey(process.Id)) return;
                var before = process.PriorityClass;
                if (before == target) return;
                process.PriorityClass = target;
                _changed[process.Id] = before;
            }
            catch
            {
                // Some processes (including protected ones) can't be changed; skip them.
            }
        }
    }

    public void Disable()
    {
        if (!On) return;
        On = false;

        foreach (var (pid, before) in _changed)
        {
            try
            {
                using var p = Process.GetProcessById(pid);
                p.PriorityClass = before;
            }
            catch
            {
                // The app has closed since; nothing to restore.
            }
        }
        _changed.Clear();

        if (_previousPlan != null) RunPowercfg($"/setactive {_previousPlan}", out _);
    }

    public string Status => On
        ? $"On · {_planNote} · {_changed.Count} app(s) adjusted"
        : "Off";

    private static string? ActivePlan()
    {
        RunPowercfg("/getactivescheme", out var output);
        var match = Regex.Match(output, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
        return match.Success ? match.Value : null;
    }

    private static int RunPowercfg(string args, out string output)
    {
        output = "";
        try
        {
            using var p = Process.Start(new ProcessStartInfo("powercfg", args)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
            });
            if (p == null) return -1;
            output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(3000);
            return p.HasExited ? p.ExitCode : -1;
        }
        catch
        {
            return -1;
        }
    }
}
