namespace SteamLibraryFixer.Core.Steam;

/// <summary>Disk space, mount point, and directory size helpers.</summary>
public static class StorageInfo
{
    /// <summary>
    /// Resolves the filesystem mount point containing <paramref name="path"/>.
    /// On Linux this parses /proc/self/mountinfo and picks the longest matching mount,
    /// so paths on separate disks report their own free space.
    /// </summary>
    public static string GetMountPoint(string path)
    {
        string full;
        try { full = Path.GetFullPath(path); }
        catch { return path; }

        if (OperatingSystem.IsWindows())
            return Path.GetPathRoot(full) ?? full;

        if (OperatingSystem.IsLinux())
        {
            string? best = null;
            try
            {
                foreach (var line in File.ReadLines("/proc/self/mountinfo"))
                {
                    // Format: id parent major:minor root mountPoint options ... - fstype source ...
                    int sep = line.IndexOf(" - ", StringComparison.Ordinal);
                    if (sep < 0) continue;
                    string before = line[..sep];
                    var fields = before.Split(' ');
                    if (fields.Length < 5) continue;
                    string mount = UnescapeMountInfo(fields[4]);
                    if (!IsWithinMount(full, mount)) continue;
                    if (best == null || mount.Length > best.Length) best = mount;
                }
            }
            catch
            {
                // Fall back below.
            }
            if (best != null) return best;
        }
        else
        {
            // macOS and others: pick the longest DriveInfo root containing the path.
            try
            {
                DriveInfo? bestDrive = null;
                foreach (var drive in DriveInfo.GetDrives())
                {
                    string root = drive.RootDirectory.FullName;
                    if (!IsWithinMount(full, root)) continue;
                    if (bestDrive == null || root.Length > bestDrive.RootDirectory.FullName.Length) bestDrive = drive;
                }
                if (bestDrive != null) return bestDrive.RootDirectory.FullName;
            }
            catch
            {
                // Fall through.
            }
        }

        return Path.GetPathRoot(full) ?? full;
    }

    public static long GetFreeSpace(string path)
    {
        try
        {
            string mount = GetMountPoint(path);
            return new DriveInfo(mount).AvailableFreeSpace;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Stable storage key used for filtering: drive letter on Windows, mount point on Linux/macOS.</summary>
    public static string GetStorageKey(string path) => GetMountPoint(path);

    /// <summary>
    /// Human-readable storage label. Windows uses drive letters (e.g. "C: (OS)"); Linux/macOS uses
    /// the mount point with volume label when available.
    /// </summary>
    public static string GetStorageLabel(string path)
    {
        if (string.IsNullOrEmpty(path)) return "Unknown storage";
        string mount = GetMountPoint(path);
        try
        {
            var drive = new DriveInfo(mount);
            string label = drive.IsReady ? drive.VolumeLabel : "";
            if (OperatingSystem.IsWindows())
            {
                string letter = mount.TrimEnd('\\', '/');
                return string.IsNullOrWhiteSpace(label) ? letter : $"{letter} ({label})";
            }
            if (!string.IsNullOrWhiteSpace(label)) return $"{label} ({mount})";
        }
        catch
        {
            // Fall back to mount point.
        }
        return mount;
    }

    public static long GetDirectorySize(string path)
    {
        if (!Directory.Exists(path)) return 0;
        try
        {
            return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Sum(f =>
                {
                    try { return new FileInfo(f).Length; }
                    catch { return 0L; }
                });
        }
        catch
        {
            return 0;
        }
    }

    private static bool IsWithinMount(string fullPath, string mount)
    {
        string normalized = mount.TrimEnd('/');
        if (normalized.Length == 0) return fullPath.StartsWith('/');
        return fullPath == normalized || fullPath.StartsWith(normalized + "/", StringComparison.Ordinal);
    }

    private static string UnescapeMountInfo(string value)
    {
        if (!value.Contains('\\')) return value;
        return value
            .Replace("\\040", " ")
            .Replace("\\011", "\t")
            .Replace("\\012", "\n")
            .Replace("\\134", "\\");
    }
}
