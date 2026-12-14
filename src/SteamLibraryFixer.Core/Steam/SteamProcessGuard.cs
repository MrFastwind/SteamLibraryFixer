using System.Diagnostics;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>Detects whether a Steam client process is currently running.</summary>
public static class SteamProcessGuard
{
    public static bool IsSteamRunning()
    {
        // Test-only escape hatch so unit tests do not depend on the host's Steam process.
        if (Environment.GetEnvironmentVariable("SLF_IGNORE_STEAM_GUARD") == "1") return false;
        try
        {
            if (OperatingSystem.IsLinux())
                return IsSteamRunningLinux();
            return Process.GetProcesses().Any(p =>
            {
                try { return p.ProcessName.StartsWith("steam", StringComparison.OrdinalIgnoreCase); }
                catch { return false; }
                finally { p.Dispose(); }
            });
        }
        catch
        {
            // Fail closed: if process detection fails, refuse destructive operations.
            return true;
        }
    }

    private static bool IsSteamRunningLinux()
    {
        foreach (var dir in Directory.EnumerateDirectories("/proc"))
        {
            string name = Path.GetFileName(dir);
            if (!int.TryParse(name, out int pid) || pid == Environment.ProcessId) continue;
            try
            {
                string comm = File.ReadAllText(Path.Combine(dir, "comm")).Trim();
                if (comm.Equals("steam", StringComparison.OrdinalIgnoreCase) ||
                    comm.StartsWith("steamwebhelper", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch
            {
                // Process disappeared or is not readable; ignore.
            }
        }
        return false;
    }
}
