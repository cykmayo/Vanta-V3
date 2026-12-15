using System.IO;
using System.Text.Json;

namespace Vanta.Services;

/// <summary>Everything the user sets, saved to %AppData%\Vanta V3\settings.json.</summary>
internal sealed class AppSettings
{
    // Auto clicker
    public bool ClickerEnabled { get; set; }
    public bool HoldMode { get; set; } = true;
    public bool RightButton { get; set; }
    public int ToggleKey { get; set; } = 0x75; // F6
    public double Cps { get; set; } = 12;
    public double Duty { get; set; } = 30;
    public bool OnlyInRoblox { get; set; } = true;

    // Crosshair
    public CrosshairSettings Crosshair { get; set; } = new();

    // FastFlags
    public string FlagsJson { get; set; } = "{\n}";

    // Performance Mode
    public bool PerfAuto { get; set; }

    private static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name);

    private static string FilePath => Path.Combine(Folder, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            // A damaged settings file falls back to the defaults.
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Saving is best-effort; the app keeps working without it.
        }
    }
}

internal sealed class CrosshairSettings
{
    public bool Enabled { get; set; }
    public string Style { get; set; } = "Cross";
    public string Color { get; set; } = "#00FF7F";
    public double Size { get; set; } = 10;
    public double Thickness { get; set; } = 2;
    public double Gap { get; set; } = 4;
    public double Opacity { get; set; } = 100;
    public bool Outline { get; set; } = true;
}
