namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Validates manifest-derived paths so destructive operations stay inside the intended
/// library/steamapps/common directory.
/// </summary>
public static class PathSafety
{
    /// <summary>Returns an error message when installDir is unsafe, otherwise null.</summary>
    public static string? ValidateInstallDir(string? installDir)
    {
        if (string.IsNullOrWhiteSpace(installDir)) return "installdir is empty";
        if (installDir.IndexOfAny(new[] { '\0', '\r', '\n' }) >= 0) return "installdir contains control characters";
        if (Path.IsPathRooted(installDir) || installDir.StartsWith('/') || installDir.StartsWith('\\'))
            return "installdir must be relative";

        var parts = installDir.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "installdir is empty";
        foreach (var part in parts)
        {
            if (part == "." || part == "..")
                return "installdir must not contain '.' or '..' segments";
            if (part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "installdir contains invalid characters";
        }
        return null;
    }

    /// <summary>
    /// Resolves <paramref name="installDir"/> under <paramref name="libraryPath"/>/steamapps/common
    /// and verifies the result is strictly contained. Returns null when unsafe.
    /// </summary>
    public static string? ResolveCommonDir(string libraryPath, string? installDir)
    {
        if (ValidateInstallDir(installDir) != null) return null;
        try
        {
            string baseDir = Path.GetFullPath(Path.Combine(libraryPath, "steamapps", "common"));
            string candidate = Path.GetFullPath(Path.Combine(baseDir, installDir!));
            return IsStrictlyUnder(baseDir, candidate) ? candidate : null;
        }
        catch
        {
            return null;
        }
    }

    public static string? ResolveCommonRoot(string libraryPath)
    {
        try { return Path.GetFullPath(Path.Combine(libraryPath, "steamapps", "common")); }
        catch { return null; }
    }

    /// <summary>True when candidate is inside baseDir (not equal to it).</summary>
    public static bool IsStrictlyUnder(string baseDir, string candidate)
    {
        try
        {
            string basis = Path.GetFullPath(baseDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string full = Path.GetFullPath(candidate);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return full.StartsWith(basis + Path.DirectorySeparatorChar, comparison) ||
                   full.StartsWith(basis + Path.AltDirectorySeparatorChar, comparison);
        }
        catch
        {
            return false;
        }
    }

    public static bool SamePath(string a, string b)
    {
        try
        {
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(
                Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                comparison);
        }
        catch
        {
            return false;
        }
    }
}
