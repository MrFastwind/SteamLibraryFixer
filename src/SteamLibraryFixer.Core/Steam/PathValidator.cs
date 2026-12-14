namespace SteamLibraryFixer.Core.Steam;

/// <summary>Validates Steam installation directories by checking for platform-specific binaries.</summary>
public static class PathValidator
{
    public static bool IsValidSteamPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return false;

        var os = SteamPathResolver.DetectOs();
        if (os == SteamOs.Windows)
        {
            return File.Exists(Path.Combine(path, "steam.exe")) || File.Exists(Path.Combine(path, "steamclient.dll"));
        }
        if (os == SteamOs.MacOS)
        {
            return Directory.Exists(Path.Combine(path, "Steam.app")) || File.Exists(Path.Combine(path, "steam"));
        }
        return File.Exists(Path.Combine(path, "steam")) || File.Exists(Path.Combine(path, "steam.sh"));
    }
}
