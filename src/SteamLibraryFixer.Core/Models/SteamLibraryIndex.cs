namespace SteamLibraryFixer.Core.Models;

/// <summary>In-memory index of Steam libraries and applications.</summary>
public class SteamLibraryIndex
{
    private readonly Dictionary<int, SteamLibrary> _librariesById = new();
    private readonly Dictionary<string, SteamLibrary> _librariesByPath = new(StringComparer.Ordinal);
    private readonly Dictionary<int, SteamApp> _appsByAppId = new();

    public string SteamRootPath { get; }

    public SteamLibraryIndex(string steamRootPath)
    {
        SteamRootPath = steamRootPath;
    }

    public void AddLibrary(SteamLibrary? library)
    {
        if (library == null) return;
        _librariesById[library.LibraryId] = library;
        _librariesByPath[library.Path] = library;
    }

    public SteamLibrary? GetLibraryById(int libraryId) =>
        _librariesById.TryGetValue(libraryId, out var lib) ? lib : null;

    public SteamLibrary? GetLibraryByPath(string path) =>
        _librariesByPath.TryGetValue(path, out var lib) ? lib : null;

    public SteamLibrary? GetLibraryForApp(int appId)
    {
        if (!_appsByAppId.TryGetValue(appId, out var app)) return null;
        return GetLibraryById(app.LibraryId);
    }

    public void RegisterApp(SteamApp? app)
    {
        if (app == null) return;
        _appsByAppId[app.AppId] = app;
    }

    public SteamApp? GetAppById(int appId) =>
        _appsByAppId.TryGetValue(appId, out var app) ? app : null;

    public List<SteamLibrary> GetAllLibraries() => _librariesById.Values.ToList();
    public List<SteamApp> GetAllApps() => _appsByAppId.Values.ToList();
    public int LibraryCount => _librariesById.Count;
    public int AppCount => _appsByAppId.Count;
    public bool HasLibraryId(int libraryId) => _librariesById.ContainsKey(libraryId);
    public bool HasLibraryPath(string path) => _librariesByPath.ContainsKey(path);
    public bool HasAppId(int appId) => _appsByAppId.ContainsKey(appId);
}
