namespace SteamLibraryFixer.Core.Steam;

/// <summary>Persists user settings (Steam path, notice acceptance) in a per-user config file.</summary>
public static class ConfigStore
{
    private const string ConfigDirName = "steamlibraryfixer";
    private const string ConfigFileName = "config.properties";
    private const string KeySteamPath = "steam.path";
    private const string KeyNoticeAccepted = "notice.accepted";

    public static string GetConfigFile()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string configDir;
        if (OperatingSystem.IsWindows())
        {
            string? appData = Environment.GetEnvironmentVariable("APPDATA");
            configDir = appData != null
                ? Path.Combine(appData, ConfigDirName)
                : Path.Combine(home, "AppData", "Roaming", ConfigDirName);
        }
        else if (OperatingSystem.IsMacOS())
        {
            configDir = Path.Combine(home, "Library", "Application Support", ConfigDirName);
        }
        else
        {
            configDir = Path.Combine(home, ".config", ConfigDirName);
        }
        return Path.Combine(configDir, ConfigFileName);
    }

    public static string? ReadSavedPath() => ReadValue(KeySteamPath);

    public static void WriteSavedPath(string path) => WriteValue(KeySteamPath, path);

    public static bool IsNoticeAccepted() => ReadValue(KeyNoticeAccepted) == "1";

    public static void SetNoticeAccepted() => WriteValue(KeyNoticeAccepted, "1");

    private static string? ReadValue(string key)
    {
        string file = GetConfigFile();
        if (!File.Exists(file)) return null;
        try
        {
            foreach (var line in File.ReadAllLines(file))
            {
                int idx = line.IndexOf('=');
                if (idx <= 0) continue;
                string k = line[..idx].Trim();
                if (k != key) continue;
                string value = line[(idx + 1)..].Trim();
                return value.Length > 0 ? value : null;
            }
        }
        catch
        {
            // Unreadable config behaves like no config.
        }
        return null;
    }

    private static void WriteValue(string key, string value)
    {
        try
        {
            var values = ReadAll();
            values[key] = value.Replace("\r", "").Replace("\n", "");
            WriteAll(values);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to write config: {ex.Message}");
        }
    }

    private static Dictionary<string, string> ReadAll()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        string file = GetConfigFile();
        if (!File.Exists(file)) return values;
        try
        {
            foreach (var line in File.ReadAllLines(file))
            {
                int idx = line.IndexOf('=');
                if (idx <= 0) continue;
                string k = line[..idx].Trim();
                string v = line[(idx + 1)..].Trim();
                if (k.Length > 0) values[k] = v;
            }
        }
        catch
        {
            // Corrupt config is treated as empty.
        }
        return values;
    }

    private static void WriteAll(Dictionary<string, string> values)
    {
        string file = GetConfigFile();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var lines = new List<string> { "# Steam Library Fixer Configuration" };
        lines.AddRange(values.Select(kv => $"{kv.Key}={kv.Value}"));
        lines.Add("");
        AtomicFile.WriteAllText(file, string.Join(Environment.NewLine, lines));
    }
}
