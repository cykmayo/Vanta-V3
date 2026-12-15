using System.Diagnostics;
using System.IO;
using Vanta.Native;

namespace Vanta.Services;

/// <summary>Finds Roblox on this PC, checks whether it is running or in front, and launches BedWars.</summary>
internal static class Roblox
{
    public const string PlayerProcess = "RobloxPlayerBeta";
    public const long BedWarsPlaceId = 6872265039;

    private static readonly object Gate = new();
    private static uint _lastPid;
    private static bool _lastWasRoblox;

    /// <summary>True when the window in front belongs to the Roblox player.</summary>
    public static bool TryGetForeground(out IntPtr hwnd)
    {
        hwnd = Win32.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;
        Win32.GetWindowThreadProcessId(hwnd, out uint pid);

        lock (Gate)
        {
            if (pid == _lastPid) return _lastWasRoblox;

            bool isRoblox = false;
            try
            {
                using var p = Process.GetProcessById((int)pid);
                isRoblox = p.ProcessName.Equals(PlayerProcess, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                // The process ended or cannot be read; treat it as not Roblox.
            }

            _lastPid = pid;
            _lastWasRoblox = isRoblox;
            return isRoblox;
        }
    }

    public static bool IsForeground() => TryGetForeground(out _);

    public static bool IsRunning()
    {
        var procs = Process.GetProcessesByName(PlayerProcess);
        foreach (var p in procs) p.Dispose();
        return procs.Length > 0;
    }

    /// <summary>Every installed Roblox player folder (the ones holding RobloxPlayerBeta.exe).</summary>
    public static IEnumerable<string> VersionFolders()
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Roblox", "Versions"),
        };

        foreach (var root in roots)
        {
            if (!Directory.Exists(root)) continue;
            string[] dirs;
            try { dirs = Directory.GetDirectories(root); }
            catch { continue; }

            foreach (var dir in dirs)
            {
                if (File.Exists(Path.Combine(dir, PlayerProcess + ".exe"))) yield return dir;
            }
        }
    }

    public static string? LatestVersionFolder()
    {
        return VersionFolders()
            .OrderByDescending(d => File.GetLastWriteTimeUtc(Path.Combine(d, PlayerProcess + ".exe")))
            .FirstOrDefault();
    }

    public static void LaunchBedWars()
    {
        Process.Start(new ProcessStartInfo($"roblox://experiences/start?placeId={BedWarsPlaceId}")
        {
            UseShellExecute = true,
        });
    }
}
