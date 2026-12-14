namespace SteamLibraryFixer.Core.Steam;

/// <summary>Path helpers for Steam directory layouts.</summary>
public static class PathUtility
{
    public static string? CompileDownloadPath(string? steamRootPath, int appId) =>
        steamRootPath == null ? null : Path.Combine(steamRootPath, "steamapps", "downloading", appId.ToString());

    public static string? CompileLibraryFoldersPath(string? steamRootPath)
    {
        if (steamRootPath == null) return null;
        string primary = Path.Combine(steamRootPath, "config", "libraryfolders.vdf");
        if (File.Exists(primary)) return primary;
        return Path.Combine(steamRootPath, "steamapps", "libraryfolders.vdf");
    }

    public static string LibraryFoldersPathForWrite(string steamRootPath)
    {
        string primary = Path.Combine(steamRootPath, "config", "libraryfolders.vdf");
        if (File.Exists(primary)) return primary;
        string fallback = Path.Combine(steamRootPath, "steamapps", "libraryfolders.vdf");
        return File.Exists(fallback) ? fallback : primary;
    }

    public static string CommonDir(string libraryPath, string? installDir = null) =>
        installDir == null
            ? Path.Combine(libraryPath, "steamapps", "common")
            : Path.Combine(libraryPath, "steamapps", "common", installDir);

    public static string ManifestPath(string libraryPath, int appId) =>
        Path.Combine(libraryPath, "steamapps", $"appmanifest_{appId}.acf");

    public static string DownloadingDir(string libraryPath, int appId) =>
        Path.Combine(libraryPath, "steamapps", "downloading", appId.ToString());

    public static string ShaderCacheDir(string libraryPath, int appId) =>
        Path.Combine(libraryPath, "steamapps", "shadercache", appId.ToString());

    public static string StagingTempDir(string libraryPath, int appId) =>
        Path.Combine(libraryPath, "steamapps", "temp", appId.ToString());
}
