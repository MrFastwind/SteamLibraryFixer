using SteamLibraryFixer.Core.Models;
using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Steam;

public enum SteamOs { Windows, MacOS, Linux, Unknown }

/// <summary>Resolves Steam installation paths, libraries, and app manifests.</summary>
public static class SteamPathResolver
{
    public static SteamOs DetectOs()
    {
        string os = (Environment.GetEnvironmentVariable("OS") ?? System.Runtime.InteropServices.RuntimeInformation.OSDescription).ToLowerInvariant();
        if (os.Contains("win")) return SteamOs.Windows;
        if (os.Contains("mac") || os.Contains("darwin")) return SteamOs.MacOS;
        if (os.Contains("nix") || os.Contains("nux") || os.Contains("aix")) return SteamOs.Linux;
        // Fallback on runtime OS for platforms where OS env is absent (Linux containers).
        if (OperatingSystem.IsWindows()) return SteamOs.Windows;
        if (OperatingSystem.IsMacOS()) return SteamOs.MacOS;
        if (OperatingSystem.IsLinux()) return SteamOs.Linux;
        return SteamOs.Unknown;
    }

    public static List<string> GetDefaultLibraryPaths()
    {
        var os = DetectOs();
        var paths = new List<string>();
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        switch (os)
        {
            case SteamOs.Windows:
                string? programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)")
                                       ?? Environment.GetEnvironmentVariable("ProgramFiles");
                if (programFiles != null) paths.Add(Path.Combine(programFiles, "Steam"));
                break;
            case SteamOs.MacOS:
                paths.Add(Path.Combine(home, "Library", "Application Support", "Steam"));
                break;
            default:
                paths.Add(Path.Combine(home, ".local", "share", "Steam"));
                paths.Add(Path.Combine(home, ".steam", "steam"));
                break;
        }
        return paths;
    }

    public static SteamLibraryIndex CreateLibraryIndex(string? steamRootPath)
    {
        var resolvedRoot = steamRootPath;
        if (string.IsNullOrEmpty(resolvedRoot))
        {
            var defaults = GetDefaultLibraryPaths();
            resolvedRoot = defaults.Count > 0 ? defaults[0] : null;
        }

        var index = new SteamLibraryIndex(resolvedRoot ?? "");
        if (string.IsNullOrEmpty(resolvedRoot) || !Directory.Exists(resolvedRoot))
            return index;

        string? libraryFoldersFile = null;
        string primary = Path.Combine(resolvedRoot, "config", "libraryfolders.vdf");
        string fallback = Path.Combine(resolvedRoot, "steamapps", "libraryfolders.vdf");
        if (File.Exists(primary)) libraryFoldersFile = primary;
        else if (File.Exists(fallback)) libraryFoldersFile = fallback;

        if (libraryFoldersFile != null)
        {
            var root = SteamVdfWrapper.ReadLibraryFolders(libraryFoldersFile);
            if (root != null)
            {
                foreach (var entry in SteamVdfWrapper.ExtractLibraries(root))
                {
                    var library = new SteamLibrary(entry.LibraryId, entry.Path)
                    {
                        FreeSpaceBytes = StorageInfo.GetFreeSpace(entry.Path)
                    };
                    index.AddLibrary(library);
                }
            }
        }

        foreach (var lib in index.GetAllLibraries())
        {
            try { LoadAppsForLibrary(lib, index); }
            catch
            {
                // A missing/inaccessible library must not hide the remaining libraries.
            }
        }

        try { CompatToolResolver.Populate(index, resolvedRoot); }
        catch
        {
            // Compatibility metadata is optional.
        }
        try { AppClassifier.Populate(index); }
        catch
        {
            // Classification is heuristic; default is Game.
        }

        return index;
    }

    public static List<SteamLibrary> ResolveLibraries(string? steamRootPath)
    {
        var libraries = new List<SteamLibrary>();
        var resolvedRoot = steamRootPath;
        if (string.IsNullOrEmpty(resolvedRoot))
        {
            var defaults = GetDefaultLibraryPaths();
            resolvedRoot = defaults.Count > 0 ? defaults[0] : null;
        }
        if (string.IsNullOrEmpty(resolvedRoot) || !Directory.Exists(resolvedRoot)) return libraries;

        string? libraryFoldersFile = null;
        string primary = Path.Combine(resolvedRoot, "config", "libraryfolders.vdf");
        string fallback = Path.Combine(resolvedRoot, "steamapps", "libraryfolders.vdf");
        if (File.Exists(primary)) libraryFoldersFile = primary;
        else if (File.Exists(fallback)) libraryFoldersFile = fallback;

        if (libraryFoldersFile != null)
        {
            var root = SteamVdfWrapper.ReadLibraryFolders(libraryFoldersFile);
            if (root != null)
            {
                foreach (var entry in SteamVdfWrapper.ExtractLibraries(root))
                {
                    libraries.Add(new SteamLibrary(entry.LibraryId, entry.Path)
                    {
                        FreeSpaceBytes = StorageInfo.GetFreeSpace(entry.Path)
                    });
                }
            }
        }
        return libraries;
    }

    public static List<SteamApp> LoadAppsForLibrary(SteamLibrary library, SteamLibraryIndex? index = null)
    {
        var apps = new List<SteamApp>();
        if (library == null || string.IsNullOrEmpty(library.Path)) return apps;

        string steamAppsDir = Path.Combine(library.Path, "steamapps");
        if (!Directory.Exists(steamAppsDir)) return apps;

        List<string> manifestFiles;
        try { manifestFiles = Directory.EnumerateFiles(steamAppsDir, "appmanifest_*.acf").ToList(); }
        catch { return apps; }

        foreach (var manifest in manifestFiles)
        {
            try { LoadAppFromManifest(library, manifest, apps, index); }
            catch
            {
                // Skip a corrupt or locked manifest without aborting the library load.
            }
        }

        library.Apps = apps;
        return apps;
    }

    private static void LoadAppFromManifest(SteamLibrary library, string manifest, List<SteamApp> apps, SteamLibraryIndex? index)
    {
        Node? appState;
        try
        {
            appState = SteamVdfWrapper.ReadAppManifest(manifest);
        }
        catch
        {
            return;
        }
        if (appState == null) return;

        string? appIdStr = appState.GetValue("appid");
        string? name = appState.GetValue("name");
        string? installDir = appState.GetValue("installdir");
        if (appIdStr == null || name == null || installDir == null) return;
        if (!int.TryParse(appIdStr, out int appId)) return;

        var app = new SteamApp
        {
            AppId = appId,
            Name = name,
            InstallDir = installDir,
            ManifestPath = manifest,
            LibraryId = library.LibraryId
        };

        string? safeInstallPath = PathSafety.ResolveCommonDir(library.Path, installDir);
        if (safeInstallPath == null)
        {
            app.InstallDirError = PathSafety.ValidateInstallDir(installDir) ?? "installdir resolves outside steamapps/common";
            app.InstallPath = "";
            app.Installed = false;
        }
        else
        {
            app.InstallPath = safeInstallPath;
            app.Installed = Directory.Exists(app.InstallPath);
        }

        app.StateFlags = ParseInt(appState.GetValue("StateFlags"));
        app.SizeOnDisk = ParseLong(appState.GetValue("SizeOnDisk"));
        app.BytesToDownload = ParseLong(appState.GetValue("BytesToDownload"));
        app.BytesDownloaded = ParseLong(appState.GetValue("BytesDownloaded"));
        app.UpdateResult = ParseInt(appState.GetValue("UpdateResult"));
        app.StagingFolder = ParseInt(appState.GetValue("StagingFolder"), library.LibraryId);

        apps.Add(app);
        index?.RegisterApp(app);
    }

    private static int ParseInt(string? s, int fallback = 0) => int.TryParse(s, out int v) ? v : fallback;
    private static long ParseLong(string? s) => long.TryParse(s, out long v) ? v : 0;
}
