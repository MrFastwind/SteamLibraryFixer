namespace SteamLibraryFixer.Core.Steam;

/// <summary>Locates Steam's locally cached capsule/hero images for an app.</summary>
public static class LibraryCacheResolver
{
    private static readonly string[] CapsuleCandidates =
    {
        "library_600x900.jpg",
        "header.jpg",
        "library_header.jpg",
        "library_hero.jpg"
    };

    private static readonly string[] HeroCandidates = { "library_hero.jpg", "library_hero_blur.jpg" };

    public static string GetLibraryCacheDir(string steamRootPath) =>
        Path.Combine(steamRootPath, "appcache", "librarycache");

    /// <summary>Returns the best cached capsule image path for the app, or null when none exists.</summary>
    public static string? GetCapsulePath(string steamRootPath, int appId) =>
        FindImage(steamRootPath, appId, CapsuleCandidates, exclude: new[] { "library_hero_blur.jpg" });

    public static string? GetHeroPath(string steamRootPath, int appId) =>
        FindImage(steamRootPath, appId, HeroCandidates, exclude: Array.Empty<string>());

    public static string? GetLogoPath(string steamRootPath, int appId) =>
        FindImage(steamRootPath, appId, new[] { "logo.png" }, exclude: Array.Empty<string>());

    private static string? FindImage(string steamRootPath, int appId, string[] preferred, string[] exclude)
    {
        if (string.IsNullOrEmpty(steamRootPath)) return null;
        string appDir = Path.Combine(GetLibraryCacheDir(steamRootPath), appId.ToString());
        if (!Directory.Exists(appDir)) return null;

        foreach (var name in preferred)
        {
            string candidate = Path.Combine(appDir, name);
            if (File.Exists(candidate)) return candidate;
        }

        var images = Directory.EnumerateFiles(appDir)
            .Where(f => IsImage(f) && !exclude.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(f => new FileInfo(f).Length)
            .ToList();
        return images.Count > 0 ? images[0] : null;
    }

    private static bool IsImage(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".jpg" or ".jpeg" or ".png" or ".webp";
    }
}
