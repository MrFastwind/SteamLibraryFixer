using SteamLibraryFixer.Core.Steam;
using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Tests;

public class SteamOperationsTests
{
    [Fact]
    public void FixDownloadStateResetsManifestAndDeletesDownloadingDir()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 730, "CS2", "cs2", installed: false, stateFlags: 1026, sizeOnDisk: 500,
            bytesToDownload: 1000, bytesDownloaded: 250, updateResult: 2, stagingFolder: 5);

        string downloading = PathUtility.DownloadingDir(temp.LibraryPath(0), 730);
        Directory.CreateDirectory(downloading);
        File.WriteAllText(Path.Combine(downloading, "partial.bin"), "x");

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(730)!;

        var plan = SteamOperations.PlanFixDownloadState(index, app);
        Assert.True(plan.CanApply);
        Assert.Contains(plan.Steps, s => s.Description.Contains("StateFlags"));
        Assert.Contains(plan.Steps, s => s.Description.Contains("StagingFolder"));

        var result = SteamOperations.ApplyFixDownloadState(index, app);
        Assert.True(result.Success, result.Message);
        Assert.False(Directory.Exists(downloading));
        Assert.True(File.Exists(app.ManifestPath + ".bak"));

        var root = VdfReader.ReadFile(app.ManifestPath)!;
        Assert.Equal("4", root.GetValue("StateFlags"));
        Assert.Equal("0", root.GetValue("BytesToDownload"));
        Assert.Equal("0", root.GetValue("BytesDownloaded"));
        Assert.Equal("0", root.GetValue("UpdateResult"));
        Assert.Equal("0", root.GetValue("StagingFolder"));
        Assert.Equal(4, app.StateFlags);
    }

    [Fact]
    public void FixDownloadStateIsNoOpWhenClean()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 440, "TF2", "tf2", installed: true, stateFlags: 4, sizeOnDisk: 1000);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(440)!;

        var plan = SteamOperations.PlanFixDownloadState(index, app);
        Assert.False(plan.CanApply);
        Assert.NotEmpty(plan.Warnings);

        var result = SteamOperations.ApplyFixDownloadState(index, app);
        Assert.True(result.Success);
    }

    [Fact]
    public void MoveGameRelocatesFilesManifestAndLibraryFoldersMap()
    {
        using var temp = TempSteamTree.Create();
        string lib0 = temp.AddLibrary(0, "steam");
        string lib1 = temp.AddLibrary(1, "lib2");
        temp.AddManifest(0, 730, "CS2", "cs2", installed: true, stateFlags: 4, sizeOnDisk: 1234);
        Directory.CreateDirectory(Path.Combine(lib0, "steamapps", "shadercache", "730"));
        File.WriteAllText(Path.Combine(lib0, "steamapps", "shadercache", "730", "s.bin"), "s");

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(730)!;
        var target = index.GetLibraryById(1)!;

        var plan = SteamOperations.PlanMoveGame(index, app, target);
        Assert.True(plan.CanApply, string.Join("; ", plan.Errors));

        string manifestBackup = app.ManifestPath + ".bak";
        var result = SteamOperations.ApplyMoveGame(index, app, target);
        Assert.True(result.Success, result.Message);

        Assert.False(Directory.Exists(Path.Combine(lib0, "steamapps", "common", "cs2")));
        Assert.True(File.Exists(Path.Combine(lib1, "steamapps", "common", "cs2", "game.exe")));
        Assert.False(File.Exists(Path.Combine(lib0, "steamapps", "appmanifest_730.acf")));
        Assert.True(File.Exists(Path.Combine(lib1, "steamapps", "appmanifest_730.acf")));
        Assert.True(File.Exists(manifestBackup));
        Assert.False(Directory.Exists(Path.Combine(lib0, "steamapps", "shadercache", "730")));
        Assert.True(Directory.Exists(Path.Combine(lib1, "steamapps", "shadercache", "730")));

        var manifest = VdfReader.ReadFile(Path.Combine(lib1, "steamapps", "appmanifest_730.acf"))!;
        Assert.Equal("1", manifest.GetValue("StagingFolder"));

        var folders = VdfReader.ReadFile(Path.Combine(temp.Root, "config", "libraryfolders.vdf"))!;
        Assert.Null(SteamVdfWrapper.FindLibraryNode(folders, 0)!.GetValue("apps"));
        Assert.Equal("1234", SteamVdfWrapper.FindLibraryNode(folders, 1)!.GetChild("apps")!.GetValue("730"));

        // Reload index sees the app in the target library.
        var reloaded = SteamPathResolver.CreateLibraryIndex(temp.Root);
        Assert.Equal(1, reloaded.GetAppById(730)!.LibraryId);
    }

    [Fact]
    public void MoveStagingMovesPartialAndTempFilesButNotShaderCache()
    {
        using var temp = TempSteamTree.Create();
        string lib0 = temp.AddLibrary(0, "steam");
        string lib1 = temp.AddLibrary(1, "lib2");
        temp.AddManifest(0, 440, "TF2", "tf2", installed: true, stateFlags: 4, sizeOnDisk: 100);
        // Partial download and staged update files (temp) live in the wrong library.
        Directory.CreateDirectory(Path.Combine(lib0, "steamapps", "downloading", "440"));
        File.WriteAllText(Path.Combine(lib0, "steamapps", "downloading", "440", "p.bin"), "p");
        Directory.CreateDirectory(Path.Combine(lib0, "steamapps", "temp", "440"));
        File.WriteAllText(Path.Combine(lib0, "steamapps", "temp", "440", "t.bin"), "t");
        // Shader cache is not staging data and must stay where it is.
        Directory.CreateDirectory(Path.Combine(lib0, "steamapps", "shadercache", "440"));
        File.WriteAllText(Path.Combine(lib0, "steamapps", "shadercache", "440", "c.bin"), "c");

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(440)!;
        var target = index.GetLibraryById(1)!;

        var plan = SteamOperations.PlanMoveStaging(index, app, target);
        Assert.True(plan.CanApply, string.Join("; ", plan.Errors));
        Assert.Contains(plan.Steps, s => s.Description.Contains("staged update files"));

        var result = SteamOperations.ApplyMoveStaging(index, app, target);
        Assert.True(result.Success, result.Message);

        Assert.False(Directory.Exists(Path.Combine(lib0, "steamapps", "downloading", "440")));
        Assert.True(File.Exists(Path.Combine(lib1, "steamapps", "downloading", "440", "p.bin")));
        Assert.False(Directory.Exists(Path.Combine(lib0, "steamapps", "temp", "440")));
        Assert.True(File.Exists(Path.Combine(lib1, "steamapps", "temp", "440", "t.bin")));
        Assert.True(File.Exists(Path.Combine(lib0, "steamapps", "shadercache", "440", "c.bin")));
        Assert.False(Directory.Exists(Path.Combine(lib1, "steamapps", "shadercache", "440")));

        var manifest = VdfReader.ReadFile(app.ManifestPath)!;
        Assert.Equal("1", manifest.GetValue("StagingFolder"));
        Assert.True(File.Exists(Path.Combine(lib0, "steamapps", "common", "tf2", "game.exe")));
    }

    [Fact]
    public void MoveStagingOnlyUpdatesStagingFolderWhenNoStagedFilesExist()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddLibrary(1, "lib2");
        temp.AddManifest(0, 440, "TF2", "tf2", installed: true, stateFlags: 4, sizeOnDisk: 100);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(440)!;
        var target = index.GetLibraryById(1)!;

        var plan = SteamOperations.PlanMoveStaging(index, app, target);
        Assert.True(plan.CanApply, string.Join("; ", plan.Errors));
        var result = SteamOperations.ApplyMoveStaging(index, app, target);
        Assert.True(result.Success, result.Message);
        Assert.Equal("1", VdfReader.ReadFile(app.ManifestPath)!.GetValue("StagingFolder"));
    }

    [Fact]
    public void RestoreManifestBackupRestoresBakAndKeepsCurrent()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 730, "CS2", "cs2", installed: true, stateFlags: 1026, sizeOnDisk: 500,
            bytesToDownload: 100, stagingFolder: 3);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(730)!;
        Assert.True(SteamOperations.ApplyFixDownloadState(index, app).Success);
        Assert.True(SteamOperations.HasManifestBackup(app));

        var result = SteamOperations.RestoreManifestBackup(app);
        Assert.True(result.Success, result.Message);
        var restored = VdfReader.ReadFile(app.ManifestPath)!;
        Assert.Equal("1026", restored.GetValue("StateFlags"));
        Assert.True(Directory.EnumerateFiles(Path.GetDirectoryName(app.ManifestPath)!, Path.GetFileName(app.ManifestPath) + ".pre-restore.bak.*").Any());
    }

    [Fact]
    public void AuditReportsOrphanFolderAndAppIdMismatch()
    {
        using var temp = TempSteamTree.Create();
        string lib = temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 730, "CS2", "cs2", installed: true, stateFlags: 4, sizeOnDisk: 500);
        Directory.CreateDirectory(Path.Combine(lib, "steamapps", "common", "OrphanGame"));
        Directory.CreateDirectory(Path.Combine(lib, "steamapps", "downloading", "999"));

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var report = SteamOperations.AuditLibrary(index);

        Assert.True(report.HasProblems);
        Assert.Contains(report.Issues, i => i.Message.Contains("orphaned game folder") && i.Message.Contains("OrphanGame"));
        Assert.Contains(report.Issues, i => i.Message.Contains("stale partial download") && i.Message.Contains("999"));
    }

    [Fact]
    public void AuditCleanTreeReportsNoProblems()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 730, "CS2", "cs2", installed: true, stateFlags: 4, sizeOnDisk: 500);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var report = SteamOperations.AuditLibrary(index);

        Assert.False(report.HasProblems);
        Assert.Contains(report.Issues, i => i.Message.Contains("No manifest or library problems"));
    }

    [Fact]
    public void BuildsSteamAndImageUrls()
    {
        Assert.Equal("steam://validate/730", SteamUris.ValidateApp(730));
        Assert.Contains("library_600x900_2x.jpg", ImageCacheService.GetRemoteCapsuleUrls(730)[0]);
        Assert.Contains(ImageCacheService.GetRemoteCapsuleUrls(730), u => u.EndsWith("/library_600x900.jpg"));
        Assert.Contains("/730/", ImageCacheService.GetRemoteCapsuleUrls(730)[0]);
        Assert.EndsWith("730_library_600x900.jpg", ImageCacheService.GetCachedCapsulePath(730));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/tmp/outside")]
    [InlineData("..")]
    [InlineData("")]
    public void MovePlanRejectsUnsafeInstallDir(string installDir)
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddLibrary(1, "lib2");
        temp.AddManifest(0, 730, "CS2", installDir, installed: false, stateFlags: 4, sizeOnDisk: 100);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(730)!;
        Assert.NotNull(app.InstallDirError);
        Assert.Equal("", app.InstallPath);

        var target = index.GetLibraryById(1)!;
        var plan = SteamOperations.PlanMoveGame(index, app, target);
        Assert.False(plan.CanApply);
        Assert.Contains(plan.Errors, e => e.Contains("Unsafe installdir"));
    }

    [Fact]
    public void CopyDirectoryVerifiedRefusesAndPreservesExistingTarget()
    {
        using var temp = TempSteamTree.Create();
        string source = Path.Combine(temp.Root, "src");
        string target = Path.Combine(temp.Root, "dst");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(source, "new.txt"), "new");
        File.WriteAllText(Path.Combine(target, "keep.txt"), "keep");

        Assert.Throws<IOException>(() => SteamOperations.CopyDirectoryVerified(source, target));
        Assert.True(File.Exists(Path.Combine(target, "keep.txt")));
        Assert.False(File.Exists(Path.Combine(target, "new.txt")));
        Assert.True(File.Exists(Path.Combine(source, "new.txt")));
    }

    [Fact]
    public void BackupFilePreservesOriginalPrimaryBackupAcrossCalls()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 730, "CS2", "cs2", installed: true, stateFlags: 4, sizeOnDisk: 100);
        string manifest = Path.Combine(temp.LibraryPath(0), "steamapps", "appmanifest_730.acf");
        string original = File.ReadAllText(manifest);

        var log = new List<string>();
        SteamOperations.BackupFile(manifest, log);
        File.WriteAllText(manifest, original.Replace("\"StateFlags\"\t\t\"4\"", "\"StateFlags\"\t\t\"6\""));
        SteamOperations.BackupFile(manifest, log);

        Assert.Equal(original, File.ReadAllText(manifest + ".bak"));
        Assert.True(Directory.EnumerateFiles(Path.GetDirectoryName(manifest)!, "appmanifest_730.acf.bak.*").Count() >= 2);
    }

    [Fact]
    public void PlanMoveStagingRejectsMultiplePartialDownloadSources()
    {
        using var temp = TempSteamTree.Create();
        string lib0 = temp.AddLibrary(0, "steam");
        string lib1 = temp.AddLibrary(1, "lib2");
        temp.AddLibrary(2, "lib3");
        temp.AddManifest(0, 440, "TF2", "tf2", installed: true, stateFlags: 4, sizeOnDisk: 100);
        Directory.CreateDirectory(Path.Combine(lib0, "steamapps", "downloading", "440"));
        Directory.CreateDirectory(Path.Combine(lib1, "steamapps", "downloading", "440"));

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(440)!;
        var target = index.GetLibraryById(2)!;

        var plan = SteamOperations.PlanMoveStaging(index, app, target);
        Assert.False(plan.CanApply);
        Assert.Contains(plan.Errors, e => e.Contains("Multiple partial download folders"));
    }

    [Fact]
    public void MovePlanRejectsSameLibraryAndExistingTarget()
    {
        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 440, "TF2", "tf2", installed: true, stateFlags: 4, sizeOnDisk: 100);

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var app = index.GetAppById(440)!;
        var lib = index.GetLibraryById(0)!;

        var plan = SteamOperations.PlanMoveGame(index, app, lib);
        Assert.False(plan.CanApply);
        Assert.NotEmpty(plan.Errors);
    }
}
