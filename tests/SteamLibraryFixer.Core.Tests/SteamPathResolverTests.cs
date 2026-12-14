using SteamLibraryFixer.Core.Models;
using SteamLibraryFixer.Core.Steam;

namespace SteamLibraryFixer.Core.Tests;

public class SteamPathResolverTests
{
    private static string Fixture(string name) =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    [Fact]
    public void ExtractsLibraryEntriesFromFixture()
    {
        var root = SteamVdfWrapper.ReadLibraryFolders(Fixture("libraryfolders.vdf"))!;
        var entries = SteamVdfWrapper.ExtractLibraries(root);
        Assert.Equal(2, entries.Count);
        Assert.Equal(0, entries[0].LibraryId);
        Assert.Equal("/home/user/.local/share/Steam", entries[0].Path);
        Assert.Equal(1, entries[1].LibraryId);
        Assert.Equal("/mnt/secondary/SteamLibrary", entries[1].Path);
    }

    [Fact]
    public void ExtractsAppIdsFromFixture()
    {
        var root = SteamVdfWrapper.ReadLibraryFolders(Fixture("libraryfolders.vdf"))!;
        var ids = SteamVdfWrapper.ExtractAppIds(root);
        Assert.Equal(2, ids.Count);
        Assert.Contains("730", ids);
        Assert.Contains("440", ids);
    }

    [Fact]
    public void BuildsIndexAndLoadsAppsFromFakeSteamTree()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddLibrary(1, "library2");
        temp.AddManifest(0, 730, "Counter-Strike", "csgo", installed: true, stateFlags: 4, sizeOnDisk: 1000);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        Assert.Equal(2, index.LibraryCount);
        Assert.Equal(1, index.AppCount);
        var app = index.GetAppById(730)!;
        Assert.Equal("Counter-Strike", app.Name);
        Assert.Equal(0, app.LibraryId);
        Assert.True(app.Installed);
        Assert.Equal(1000, app.SizeOnDisk);
        Assert.Equal(4, app.StateFlags);
    }

    [Fact]
    public void ResolvesMountPointAndFreeSpace()
    {
        string mount = StorageInfo.GetMountPoint(Path.GetTempPath());
        Assert.False(string.IsNullOrWhiteSpace(mount));
        Assert.StartsWith(mount, Path.GetFullPath(Path.GetTempPath()));
        Assert.True(StorageInfo.GetFreeSpace(Path.GetTempPath()) > 0);
        if (OperatingSystem.IsLinux())
            Assert.Equal("/", StorageInfo.GetMountPoint("/"));
        Assert.False(string.IsNullOrWhiteSpace(StorageInfo.GetStorageLabel(Path.GetTempPath())));
    }

    [Fact]
    public void ResolvesCapsuleFromLibraryCache()
    {
        using var temp = TempSteamTree.Create();
        string cacheDir = Path.Combine(temp.Root, "appcache", "librarycache", "730");
        Directory.CreateDirectory(cacheDir);
        string capsule = Path.Combine(cacheDir, "library_600x900.jpg");
        File.WriteAllText(capsule, "fake");

        Assert.Equal(capsule, LibraryCacheResolver.GetCapsulePath(temp.Root, 730));
        Assert.Null(LibraryCacheResolver.GetCapsulePath(temp.Root, 999));
    }
}
