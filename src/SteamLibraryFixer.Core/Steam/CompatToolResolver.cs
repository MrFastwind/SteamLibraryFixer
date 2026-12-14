using SteamLibraryFixer.Core.Models;
using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Reads Steam's Linux per-app compatibility tool settings (Proton / Steam Linux Runtime)
/// from config/config.vdf and marks runtime entries so the UI can hide them.
/// </summary>
public static class CompatToolResolver
{
    public static bool IsLinux => SteamPathResolver.DetectOs() == SteamOs.Linux;

    public static void Populate(SteamLibraryIndex index, string steamRootPath)
    {
        if (!IsLinux || string.IsNullOrEmpty(steamRootPath)) return;

        var mapping = ReadCompatToolMapping(steamRootPath);
        string compatDataDir = Path.Combine(steamRootPath, "steamapps", "compatdata");

        foreach (var app in index.GetAllApps())
        {
            app.IsRuntime = IsRuntimeName(app.Name);

            if (mapping.TryGetValue(app.AppId, out string? tool) && !string.IsNullOrWhiteSpace(tool))
                app.CompatTool = tool;
            else if (mapping.TryGetValue(0, out string? defaultTool) && !string.IsNullOrWhiteSpace(defaultTool) && !app.IsRuntime)
                app.CompatTool = defaultTool + " (default)";
            else if (Directory.Exists(Path.Combine(compatDataDir, app.AppId.ToString())))
                app.CompatTool = "Proton prefix present";
        }
    }

    public static bool IsRuntimeName(string name) =>
        name.StartsWith("Proton", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase);

    public static Dictionary<int, string> ReadCompatToolMapping(string steamRootPath)
    {
        var result = new Dictionary<int, string>();
        string configPath = Path.Combine(steamRootPath, "config", "config.vdf");
        if (!File.Exists(configPath)) return result;

        Node? root;
        try { root = VdfReader.ReadFile(configPath); }
        catch { return result; }

        var mappingNode = FindPath(root, "Software", "Valve", "Steam", "CompatToolMapping");
        if (mappingNode == null) return result;

        foreach (var entry in mappingNode.Children)
        {
            if (!int.TryParse(entry.Value, out int appId)) continue;
            string? name = entry.GetValue("name");
            if (!string.IsNullOrWhiteSpace(name)) result[appId] = name;
        }
        return result;
    }

    private static Node? FindPath(Node? node, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (node == null) return null;
            node = node.GetChild(key);
        }
        return node;
    }
}
