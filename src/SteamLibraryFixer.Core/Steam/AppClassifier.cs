using System.Text.RegularExpressions;
using SteamLibraryFixer.Core.Models;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Heuristic offline classification of Steam entries into games, soundtracks,
/// software/tools, and Proton/runtime entries. Used by the UI to hide non-game items by default.
/// </summary>
public static class AppClassifier
{
    private static readonly Regex OstWord = new(@"(^|[\s\-_:(/])ost([\s\-_):/]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] SoundtrackKeywords =
    {
        "soundtrack", "original score", "original soundtrack", "music album", "ost"
    };

    private static readonly string[] SoftwareKeywords =
    {
        "software", "utility", "toolkit", "tool ", "tools", " sdk", "sdk ", "dedicated server",
        "steamworks", "redistributable", "benchmark", "3dmark", "3d mark", "wallpaper", "video editor",
        "photo editor", "game maker", "creator", "live2d", "vroid", "faceit", "editor"
    };

    public static void Populate(SteamLibraryIndex index)
    {
        foreach (var app in index.GetAllApps())
        {
            app.Kind = Classify(app.Name, app.InstallDir);
            if (app.Kind == AppKind.Runtime) app.IsRuntime = true;
        }
    }

    public static AppKind Classify(string? name, string? installDir = null)
    {
        string combined = $"{name} {installDir}".Trim();
        if (string.IsNullOrEmpty(combined)) return AppKind.Game;
        string lower = combined.ToLowerInvariant();

        if (CompatToolResolver.IsRuntimeName(name ?? "") ||
            lower.Contains("steam linux runtime") ||
            lower.StartsWith("proton "))
            return AppKind.Runtime;

        if (SoundtrackKeywords.Any(k => k == "ost" ? OstWord.IsMatch(lower) : lower.Contains(k)))
            return AppKind.Soundtrack;

        if (SoftwareKeywords.Any(lower.Contains))
            return AppKind.Software;

        return AppKind.Game;
    }
}
