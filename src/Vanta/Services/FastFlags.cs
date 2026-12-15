using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vanta.Services;

/// <summary>
/// Reads and writes Roblox FastFlags (ClientSettings\ClientAppSettings.json in each Roblox install).
/// Since 29 September 2025 Roblox only uses flags on its official allowlist and quietly ignores the rest.
/// </summary>
internal static class FastFlags
{
    public const string FpsFlag = "DFIntTaskSchedulerTargetFps";

    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    public static bool TryParse(string text, out JsonObject flags, out string error)
    {
        flags = new JsonObject();
        error = "";
        try
        {
            var node = JsonNode.Parse(
                string.IsNullOrWhiteSpace(text) ? "{}" : text,
                documentOptions: new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                });

            if (node is JsonObject obj)
            {
                flags = obj;
                return true;
            }

            error = "the flags must sit inside { and }.";
            return false;
        }
        catch (JsonException ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static string Format(JsonObject flags) => flags.ToJsonString(Pretty);

    /// <summary>Writes the flags into every Roblox install found. Returns how many installs were updated.</summary>
    public static int Apply(JsonObject flags)
    {
        int written = 0;
        string json = Format(flags);

        foreach (var dir in Roblox.VersionFolders())
        {
            try
            {
                var settingsDir = Path.Combine(dir, "ClientSettings");
                Directory.CreateDirectory(settingsDir);
                File.WriteAllText(Path.Combine(settingsDir, "ClientAppSettings.json"), json);
                written++;
            }
            catch
            {
                // One locked or protected folder should not stop the others.
            }
        }

        return written;
    }
}
