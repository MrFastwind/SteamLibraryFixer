using SteamLibraryFixer.Core.Steam;
using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Tests;

/// <summary>Builds a temporary fake Steam installation with libraries and manifests for tests.</summary>
public sealed class TempSteamTree : IDisposable
{
    public string Root { get; }

    private readonly List<(int Id, string Path)> _libraries = new();

    private TempSteamTree(string root) => Root = root;

    public static TempSteamTree Create()
    {
        string root = Path.Combine(Path.GetTempPath(), "slf-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return new TempSteamTree(root);
    }

    public string AddLibrary(int id, string relativePath)
    {
        string path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.Combine(path, "steamapps", "common"));
        _libraries.Add((id, path));
        WriteLibraryFolders();
        return path;
    }

    public string LibraryPath(int id) => _libraries.First(l => l.Id == id).Path;

    public void AddManifest(int libraryId, int appId, string name, string installDir, bool installed, int stateFlags, long sizeOnDisk,
        long bytesToDownload = 0, long bytesDownloaded = 0, int updateResult = 0, int? stagingFolder = null)
    {
        string libPath = LibraryPath(libraryId);
        var root = new Node("AppState", TokenType.String, NodeType.Container);
        root.Children.Add(StringNodeFactory.CreatePair("appid", appId.ToString()));
        root.Children.Add(StringNodeFactory.CreatePair("name", name));
        root.Children.Add(StringNodeFactory.CreatePair("installdir", installDir));
        root.Children.Add(StringNodeFactory.CreatePair("StateFlags", stateFlags.ToString()));
        root.Children.Add(StringNodeFactory.CreatePair("SizeOnDisk", sizeOnDisk.ToString()));
        root.Children.Add(StringNodeFactory.CreatePair("BytesToDownload", bytesToDownload.ToString()));
        root.Children.Add(StringNodeFactory.CreatePair("BytesDownloaded", bytesDownloaded.ToString()));
        root.Children.Add(StringNodeFactory.CreatePair("UpdateResult", updateResult.ToString()));
        if (stagingFolder.HasValue)
            root.Children.Add(StringNodeFactory.CreatePair("StagingFolder", stagingFolder.Value.ToString()));

        string manifestPath = System.IO.Path.Combine(libPath, "steamapps", $"appmanifest_{appId}.acf");
        VdfWriter.Default.Write(root, manifestPath);

        if (installed)
        {
            string dir = System.IO.Path.Combine(libPath, "steamapps", "common", installDir);
            Directory.CreateDirectory(dir);
            File.WriteAllText(System.IO.Path.Combine(dir, "game.exe"), "data");
        }
    }

    private void WriteLibraryFolders()
    {
        var root = new Node("libraryfolders", TokenType.String, NodeType.Container);
        foreach (var (id, path) in _libraries)
        {
            var lib = new Node(id.ToString(), TokenType.String, NodeType.Container);
            lib.Children.Add(StringNodeFactory.CreatePair("path", path));
            var apps = new Node("apps", TokenType.String, NodeType.Container);
            lib.Children.Add(apps);
            root.Children.Add(lib);
        }
        string configDir = System.IO.Path.Combine(Root, "config");
        Directory.CreateDirectory(configDir);
        VdfWriter.Default.Write(root, System.IO.Path.Combine(configDir, "libraryfolders.vdf"));
    }

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); } catch { }
    }
}
