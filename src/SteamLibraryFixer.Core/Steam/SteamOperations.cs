using SteamLibraryFixer.Core.Models;
using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Plans and applies Steam maintenance actions: manifest state repair, game relocation,
/// and staging/shader cache relocation. Mutations are validated, backed up, and written atomically.
/// </summary>
public static class SteamOperations
{
    private const string BackupSuffix = ".bak";
    private const int MaxRotatedBackups = 10;

    // ------------------------------------------------------------------ Fix download state

    public static OperationPlan PlanFixDownloadState(SteamLibraryIndex index, SteamApp app)
    {
        var plan = new OperationPlan { Title = $"Fix download state for {app.Name}" };

        if (string.IsNullOrEmpty(app.ManifestPath) || !File.Exists(app.ManifestPath))
        {
            plan.Errors.Add($"Manifest not found: {app.ManifestPath}");
            return plan;
        }

        Node? root;
        try { root = VdfReader.ReadFile(app.ManifestPath); }
        catch (Exception ex)
        {
            plan.Errors.Add($"Failed to parse manifest: {ex.Message}");
            return plan;
        }
        if (root == null)
        {
            plan.Errors.Add("Manifest parsed to an empty tree.");
            return plan;
        }

        if (GetInt(root, "StateFlags") != 4)
            plan.Steps.Add(new OperationStep("Set StateFlags to 4 (fully installed)"));
        if (GetLong(root, "BytesToDownload") != 0)
            plan.Steps.Add(new OperationStep("Reset BytesToDownload to 0"));
        if (GetLong(root, "BytesDownloaded") != 0)
            plan.Steps.Add(new OperationStep("Reset BytesDownloaded to 0"));
        if (GetInt(root, "UpdateResult") != 0)
            plan.Steps.Add(new OperationStep("Reset UpdateResult to 0"));
        if (GetInt(root, "StagingFolder", app.LibraryId) != app.LibraryId)
            plan.Steps.Add(new OperationStep($"Set StagingFolder to {app.LibraryId} (manifest's library)"));

        foreach (var lib in index.GetAllLibraries())
        {
            string downloading = PathUtility.DownloadingDir(lib.Path, app.AppId);
            if (Directory.Exists(downloading))
                plan.Steps.Add(new OperationStep($"Delete partial download folder: {downloading}", downloading));
        }

        if (plan.Steps.Count == 0)
            plan.Warnings.Add("Manifest is already in a clean installed state.");
        return plan;
    }

    public static OperationResult ApplyFixDownloadState(SteamLibraryIndex index, SteamApp app)
    {
        var log = new List<string>();
        try
        {
            if (SteamProcessGuard.IsSteamRunning())
                return OperationResult.Fail("Steam is running. Close Steam before changing manifests.");

            var plan = PlanFixDownloadState(index, app);
            if (plan.Errors.Count > 0)
                return OperationResult.Fail(string.Join("; ", plan.Errors));
            if (!plan.CanApply)
                return OperationResult.Ok("Nothing to do: manifest is already clean.", log);

            BackupFile(app.ManifestPath, log);
            var root = VdfReader.ReadFile(app.ManifestPath)
                       ?? throw new IOException("Failed to parse manifest.");
            SetField(root, "StateFlags", "4");
            SetField(root, "BytesToDownload", "0");
            SetField(root, "BytesDownloaded", "0");
            SetField(root, "UpdateResult", "0");
            SetField(root, "StagingFolder", app.LibraryId.ToString());
            VdfWriter.Default.Write(root, app.ManifestPath);
            log.Add($"Updated manifest: {app.ManifestPath}");

            // Manifest is committed; keep in-memory state in sync even if cleanup fails.
            app.StateFlags = 4;
            app.BytesToDownload = 0;
            app.BytesDownloaded = 0;
            app.UpdateResult = 0;
            app.StagingFolder = app.LibraryId;

            foreach (var lib in index.GetAllLibraries())
            {
                string downloading = PathUtility.DownloadingDir(lib.Path, app.AppId);
                if (!Directory.Exists(downloading)) continue;
                try
                {
                    Directory.Delete(downloading, recursive: true);
                    log.Add($"Deleted partial download folder: {downloading}");
                }
                catch (Exception ex)
                {
                    log.Add($"WARNING: could not delete {downloading}: {ex.Message}");
                }
            }

            return OperationResult.Ok($"Download state fixed for {app.Name}.", log);
        }
        catch (Exception ex)
        {
            log.Add($"ERROR: {ex.Message}");
            return OperationResult.Fail($"Fix failed: {ex.Message}", log);
        }
    }

    // ------------------------------------------------------------------ Force move game

    public static OperationPlan PlanMoveGame(SteamLibraryIndex index, SteamApp app, SteamLibrary target)
    {
        var plan = new OperationPlan { Title = $"Move {app.Name} to library {target.LibraryId}" };
        var source = index.GetLibraryById(app.LibraryId);
        if (source == null)
        {
            plan.Errors.Add($"Source library {app.LibraryId} not found in index.");
            return plan;
        }
        if (source.LibraryId == target.LibraryId || PathSafety.SamePath(source.Path, target.Path))
        {
            plan.Errors.Add("Source and target library are the same.");
            return plan;
        }
        if (!Directory.Exists(target.Path))
        {
            plan.Errors.Add($"Target library path does not exist: {target.Path}");
            return plan;
        }
        if (!File.Exists(app.ManifestPath))
        {
            plan.Errors.Add($"Source manifest not found: {app.ManifestPath}");
            return plan;
        }

        string? sourceAppDir = PathSafety.ResolveCommonDir(source.Path, app.InstallDir);
        string? targetAppDir = PathSafety.ResolveCommonDir(target.Path, app.InstallDir);
        if (sourceAppDir == null || targetAppDir == null)
        {
            plan.Errors.Add($"Unsafe installdir in manifest: '{app.InstallDir}'. Move refused.");
            return plan;
        }

        string targetManifest = PathUtility.ManifestPath(target.Path, app.AppId);
        if (Directory.Exists(targetAppDir) || File.Exists(targetAppDir))
            plan.Errors.Add($"Target app folder already exists: {targetAppDir}");
        if (File.Exists(targetManifest))
            plan.Errors.Add($"Target manifest already exists: {targetManifest}");

        long moveBytes = Directory.Exists(sourceAppDir) ? StorageInfo.GetDirectorySize(sourceAppDir) : app.SizeOnDisk;
        string sourceShader = PathUtility.ShaderCacheDir(source.Path, app.AppId);
        string targetShader = PathUtility.ShaderCacheDir(target.Path, app.AppId);
        string sourceDownload = PathUtility.DownloadingDir(source.Path, app.AppId);
        string targetDownload = PathUtility.DownloadingDir(target.Path, app.AppId);

        if (Directory.Exists(sourceShader))
        {
            moveBytes += StorageInfo.GetDirectorySize(sourceShader);
            if (Directory.Exists(targetShader) || File.Exists(targetShader))
                plan.Errors.Add($"Target shader cache already exists: {targetShader}");
        }
        if (Directory.Exists(sourceDownload))
        {
            moveBytes += StorageInfo.GetDirectorySize(sourceDownload);
            if (Directory.Exists(targetDownload) || File.Exists(targetDownload))
                plan.Errors.Add($"Target partial download folder already exists: {targetDownload}");
        }

        long freeBytes = StorageInfo.GetFreeSpace(target.Path);
        if (moveBytes > 0 && freeBytes > 0 && freeBytes < moveBytes)
            plan.Errors.Add($"Target disk has less free space than the game size: game needs {SteamLibrary.FormatBytes(moveBytes)} (files + caches), target has {SteamLibrary.FormatBytes(freeBytes)} free. Free up space or choose another library.");

        if (Directory.Exists(sourceAppDir))
            plan.Steps.Add(new OperationStep($"Copy game files: {sourceAppDir} -> {targetAppDir}", sourceAppDir, targetAppDir));
        else
            plan.Warnings.Add($"Game folder not found, only metadata will be moved: {sourceAppDir}");

        plan.Steps.Add(new OperationStep($"Write manifest with StagingFolder {target.LibraryId}: {targetManifest}"));
        if (Directory.Exists(sourceShader))
            plan.Steps.Add(new OperationStep($"Copy shader cache: {sourceShader} -> {targetShader}", sourceShader, targetShader));
        if (Directory.Exists(sourceDownload))
            plan.Steps.Add(new OperationStep($"Copy partial download: {sourceDownload} -> {targetDownload}", sourceDownload, targetDownload));
        plan.Steps.Add(new OperationStep($"Update libraryfolders.vdf: remove app {app.AppId} from library {source.LibraryId}, add to library {target.LibraryId}"));
        plan.Steps.Add(new OperationStep("After all metadata is written, delete source copies"));

        try
        {
            string foldersPath = PathUtility.LibraryFoldersPathForWrite(index.SteamRootPath);
            var root = File.Exists(foldersPath) ? VdfReader.ReadFile(foldersPath) : null;
            if (root == null ||
                SteamVdfWrapper.FindLibraryNode(root, source.LibraryId) == null ||
                SteamVdfWrapper.FindLibraryNode(root, target.LibraryId) == null)
                plan.Errors.Add("libraryfolders.vdf is missing a source or target library entry.");
        }
        catch (Exception ex)
        {
            plan.Errors.Add($"Cannot read libraryfolders.vdf: {ex.Message}");
        }

        return plan;
    }

    public static OperationResult ApplyMoveGame(SteamLibraryIndex index, SteamApp app, SteamLibrary target, IProgress<string>? progress = null)
    {
        var log = new List<string>();
        void Report(string message)
        {
            log.Add(message);
            progress?.Report(message);
        }

        bool targetAppCreated = false;
        bool targetManifestCreated = false;
        bool targetShaderCreated = false;
        bool targetDownloadCreated = false;
        string? sourceAppDir = null;
        string? targetAppDir = null;
        string targetManifest = "";
        string sourceShader = "", targetShader = "", sourceDownload = "", targetDownload = "";

        try
        {
            if (SteamProcessGuard.IsSteamRunning())
                return OperationResult.Fail("Steam is running. Close Steam before moving games.", log);

            var plan = PlanMoveGame(index, app, target);
            if (plan.Errors.Count > 0)
                return OperationResult.Fail(string.Join("; ", plan.Errors), log);

            var source = index.GetLibraryById(app.LibraryId)!;
            sourceAppDir = PathSafety.ResolveCommonDir(source.Path, app.InstallDir)!;
            targetAppDir = PathSafety.ResolveCommonDir(target.Path, app.InstallDir)!;
            targetManifest = PathUtility.ManifestPath(target.Path, app.AppId);
            sourceShader = PathUtility.ShaderCacheDir(source.Path, app.AppId);
            targetShader = PathUtility.ShaderCacheDir(target.Path, app.AppId);
            sourceDownload = PathUtility.DownloadingDir(source.Path, app.AppId);
            targetDownload = PathUtility.DownloadingDir(target.Path, app.AppId);
            string foldersPath = PathUtility.LibraryFoldersPathForWrite(index.SteamRootPath);

            if (Directory.Exists(sourceAppDir))
            {
                Report($"Copying game files: {sourceAppDir} -> {targetAppDir}");
                CopyDirectoryVerified(sourceAppDir, targetAppDir);
                targetAppCreated = true;
            }
            if (Directory.Exists(sourceShader))
            {
                Report($"Copying shader cache: {sourceShader} -> {targetShader}");
                CopyDirectoryVerified(sourceShader, targetShader);
                targetShaderCreated = true;
            }
            if (Directory.Exists(sourceDownload))
            {
                Report($"Copying partial download: {sourceDownload} -> {targetDownload}");
                CopyDirectoryVerified(sourceDownload, targetDownload);
                targetDownloadCreated = true;
            }

            // Metadata phase. Source data is still intact; safe to roll back target copies.
            BackupFile(app.ManifestPath, log);
            var manifestRoot = VdfReader.ReadFile(app.ManifestPath)
                               ?? throw new IOException("Failed to parse manifest.");
            SetField(manifestRoot, "StagingFolder", target.LibraryId.ToString());
            Directory.CreateDirectory(Path.GetDirectoryName(targetManifest)!);
            VdfWriter.Default.Write(manifestRoot, targetManifest);
            targetManifestCreated = true;
            CopyManifestBackup(app.ManifestPath, targetManifest, log);
            Report($"Wrote manifest: {targetManifest}");

            BackupFile(foldersPath, log);
            var foldersRoot = VdfReader.ReadFile(foldersPath)
                              ?? throw new IOException("Failed to parse libraryfolders.vdf.");
            var sourceNode = SteamVdfWrapper.FindLibraryNode(foldersRoot, source.LibraryId)
                             ?? throw new IOException("Source library node missing from libraryfolders.vdf.");
            var targetNode = SteamVdfWrapper.FindLibraryNode(foldersRoot, target.LibraryId)
                             ?? throw new IOException("Target library node missing from libraryfolders.vdf.");
            SteamVdfWrapper.RemoveLibraryAppEntry(sourceNode, app.AppId);
            SteamVdfWrapper.SetLibraryAppEntry(targetNode, app.AppId, app.SizeOnDisk.ToString());
            VdfWriter.Default.Write(foldersRoot, foldersPath);
            Report($"Updated {foldersPath}");

            // Commit. Metadata now points at the target; deletion failures only leave duplicates.
            if (SteamProcessGuard.IsSteamRunning())
                Report("WARNING: Steam started during the operation. Metadata is committed; close Steam and use Verify Files.");

            CommitDelete(sourceAppDir, log);
            CommitDelete(sourceShader, log);
            CommitDelete(sourceDownload, log);
            CommitDeleteFile(app.ManifestPath, log);

            app.LibraryId = target.LibraryId;
            app.ManifestPath = targetManifest;
            app.InstallPath = targetAppDir;
            app.StagingFolder = target.LibraryId;
            return OperationResult.Ok($"Moved {app.Name} to library {target.LibraryId}.", log);
        }
        catch (Exception ex)
        {
            Report($"ERROR: {ex.Message}");
            RollbackTarget(targetManifest, targetManifestCreated, log);

            if (targetAppCreated && sourceAppDir != null && targetAppDir != null)
                TryDeleteDirectory(targetAppDir, "rollback game copy", log);
            if (targetShaderCreated) TryDeleteDirectory(targetShader, "rollback shader cache copy", log);
            if (targetDownloadCreated) TryDeleteDirectory(targetDownload, "rollback partial download copy", log);

            return OperationResult.Fail($"Move failed: {ex.Message}", log);
        }
    }

    // ------------------------------------------------------------------ Move staging library

    public static OperationPlan PlanMoveStaging(SteamLibraryIndex index, SteamApp app, SteamLibrary target)
    {
        var plan = new OperationPlan { Title = $"Move staging to library {target.LibraryId} for {app.Name}" };
        var source = index.GetLibraryById(app.LibraryId);
        if (source == null)
        {
            plan.Errors.Add($"Source library {app.LibraryId} not found in index.");
            return plan;
        }
        if (!Directory.Exists(target.Path))
        {
            plan.Errors.Add($"Target library path does not exist: {target.Path}");
            return plan;
        }
        if (!File.Exists(app.ManifestPath))
        {
            plan.Errors.Add($"Manifest not found: {app.ManifestPath}");
            return plan;
        }

        Node? manifestRoot;
        try { manifestRoot = VdfReader.ReadFile(app.ManifestPath); }
        catch (Exception ex)
        {
            plan.Errors.Add($"Cannot parse manifest: {ex.Message}");
            return plan;
        }
        if (manifestRoot == null)
        {
            plan.Errors.Add("Manifest parsed to an empty tree.");
            return plan;
        }

        long stagingBytes = 0;
        foreach (var (label, targetDir, sources) in FindStagingSources(index, app.AppId, target.Path))
        {
            if (sources.Count > 1)
                plan.Errors.Add($"Multiple {label} folders found for this app. Clean them up manually before moving staging.");
            else if (sources.Count == 1)
            {
                if (Directory.Exists(targetDir))
                    plan.Errors.Add($"Target {label} folder already exists: {targetDir}");
                else
                {
                    stagingBytes += StorageInfo.GetDirectorySize(sources[0]);
                    plan.Steps.Add(new OperationStep($"Copy {label}: {sources[0]} -> {targetDir}", sources[0], targetDir));
                }
            }
        }

        if (stagingBytes > 0)
        {
            long freeBytes = StorageInfo.GetFreeSpace(target.Path);
            if (freeBytes > 0 && freeBytes < stagingBytes)
                plan.Errors.Add($"Not enough free space on target for staged update files: need {SteamLibrary.FormatBytes(stagingBytes)}, target has {SteamLibrary.FormatBytes(freeBytes)} free.");
        }

        if (GetInt(manifestRoot, "StagingFolder", -1) != target.LibraryId)
            plan.Steps.Add(new OperationStep($"Set StagingFolder to {target.LibraryId} in manifest"));

        if (plan.Steps.Count == 0 && plan.Errors.Count == 0)
            plan.Warnings.Add("Staging is already set to the target library and no staged update files need moving.");
        return plan;
    }

    public static OperationResult ApplyMoveStaging(SteamLibraryIndex index, SteamApp app, SteamLibrary target, IProgress<string>? progress = null)
    {
        var log = new List<string>();
        void Report(string message)
        {
            log.Add(message);
            progress?.Report(message);
        }

        var copiedTargets = new List<string>();
        var sourcesToDelete = new List<string>();

        try
        {
            if (SteamProcessGuard.IsSteamRunning())
                return OperationResult.Fail("Steam is running. Close Steam before moving staging locations.", log);

            var plan = PlanMoveStaging(index, app, target);
            if (plan.Errors.Count > 0)
                return OperationResult.Fail(string.Join("; ", plan.Errors), log);
            if (!plan.CanApply)
                return OperationResult.Ok("Nothing to do: staging is already set to the target library.", log);

            foreach (var (label, targetDir, sources) in FindStagingSources(index, app.AppId, target.Path))
            {
                if (sources.Count == 0) continue;
                if (sources.Count > 1)
                    return OperationResult.Fail($"Multiple {label} folders found. Clean them up manually first.", log);
                string sourceDir = sources[0];
                CopyDirectoryVerified(sourceDir, targetDir);
                copiedTargets.Add(targetDir);
                sourcesToDelete.Add(sourceDir);
                Report($"Copied {label} to {targetDir}");
            }

            BackupFile(app.ManifestPath, log);
            var manifestRoot = VdfReader.ReadFile(app.ManifestPath)
                               ?? throw new IOException("Failed to parse manifest.");
            SetField(manifestRoot, "StagingFolder", target.LibraryId.ToString());
            VdfWriter.Default.Write(manifestRoot, app.ManifestPath);
            Report($"Set StagingFolder to {target.LibraryId} in {app.ManifestPath}");

            // Commit staged-file cleanup after manifest is safely written.
            foreach (var sourceDir in sourcesToDelete)
                CommitDelete(sourceDir, log);

            app.StagingFolder = target.LibraryId;
            return OperationResult.Ok($"Staging moved to library {target.LibraryId} for {app.Name}.", log);
        }
        catch (Exception ex)
        {
            Report($"ERROR: {ex.Message}");
            foreach (var targetDir in copiedTargets)
                TryDeleteDirectory(targetDir, "rollback staging copy", log);
            return OperationResult.Fail($"Staging move failed: {ex.Message}", log);
        }
    }

    /// <summary>
    /// Finds staging-related folders for an app across all libraries, excluding the target library.
    /// Returns tuples of label, target directory, and existing source directories.
    /// </summary>
    private static List<(string Label, string TargetDir, List<string> Sources)> FindStagingSources(
        SteamLibraryIndex index, int appId, string targetLibraryPath)
    {
        var result = new List<(string, string, List<string>)>();

        string targetDownload = PathUtility.DownloadingDir(targetLibraryPath, appId);
        var downloadSources = index.GetAllLibraries()
            .Select(l => PathUtility.DownloadingDir(l.Path, appId))
            .Where(Directory.Exists)
            .Where(d => !PathSafety.SamePath(d, targetDownload))
            .ToList();
        result.Add(("partial download", targetDownload, downloadSources));

        string targetTemp = PathUtility.StagingTempDir(targetLibraryPath, appId);
        var tempSources = index.GetAllLibraries()
            .Select(l => PathUtility.StagingTempDir(l.Path, appId))
            .Where(Directory.Exists)
            .Where(d => !PathSafety.SamePath(d, targetTemp))
            .ToList();
        result.Add(("staged update files (temp)", targetTemp, tempSources));

        return result;
    }

    // ------------------------------------------------------------------ Restore manifest backup

    public static string? GetManifestBackupPath(SteamApp app)
    {
        if (string.IsNullOrEmpty(app.ManifestPath)) return null;
        string primary = app.ManifestPath + BackupSuffix;
        if (File.Exists(primary)) return primary;

        string dir = Path.GetDirectoryName(app.ManifestPath) ?? "";
        string name = Path.GetFileName(app.ManifestPath) + ".bak.";
        if (!Directory.Exists(dir)) return null;
        return Directory.EnumerateFiles(dir, name + "*")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }

    public static bool HasManifestBackup(SteamApp app) => GetManifestBackupPath(app) != null;

    /// <summary>Restores the manifest from its newest backup, preserving the current file uniquely.</summary>
    public static OperationResult RestoreManifestBackup(SteamApp app)
    {
        var log = new List<string>();
        try
        {
            if (SteamProcessGuard.IsSteamRunning())
                return OperationResult.Fail("Steam is running. Close Steam before restoring manifests.");
            if (string.IsNullOrWhiteSpace(app.ManifestPath))
                return OperationResult.Fail("Manifest path is empty.");

            string? backup = GetManifestBackupPath(app);
            if (backup == null)
                return OperationResult.Fail("No .bak backup exists for this manifest.");

            if (File.Exists(app.ManifestPath))
            {
                string current = UniqueBackupName(app.ManifestPath, ".pre-restore.bak");
                File.Copy(app.ManifestPath, current, overwrite: false);
                log.Add($"Saved current manifest as {current}");
            }

            AtomicFile.CopyAtomic(backup, app.ManifestPath);
            log.Add($"Restored manifest from {backup}");
            return OperationResult.Ok($"Restored manifest backup for {app.Name}.", log);
        }
        catch (Exception ex)
        {
            log.Add($"ERROR: {ex.Message}");
            return OperationResult.Fail($"Restore failed: {ex.Message}", log);
        }
    }

    // ------------------------------------------------------------------ Library audit

    public sealed record AuditIssue(string Severity, string Message);

    public sealed class AuditReport
    {
        public List<AuditIssue> Issues { get; } = new();
        public List<string> Summary { get; } = new();
        public bool HasProblems => Issues.Any(i => i.Severity == "Error" || i.Severity == "Warning");
    }

    /// <summary>Read-only consistency check across libraries, manifests, app folders, and staging files.</summary>
    public static AuditReport AuditLibrary(SteamLibraryIndex index)
    {
        var report = new AuditReport();
        var appLocations = new Dictionary<int, List<int>>();

        foreach (var lib in index.GetAllLibraries().OrderBy(l => l.LibraryId))
        {
            report.Summary.Add($"Library {lib.LibraryId}: {lib.Path} — {lib.Apps.Count} apps, {SteamLibrary.FormatBytes(lib.FreeSpaceBytes)} free");
            if (!Directory.Exists(lib.Path))
            {
                report.Issues.Add(new AuditIssue("Error", $"Library {lib.LibraryId} path is missing: {lib.Path}"));
                continue;
            }

            var referencedDirs = new HashSet<string>(StringComparer.Ordinal);
            var referencedRoots = new HashSet<string>(StringComparer.Ordinal);

            foreach (var app in lib.Apps)
            {
                if (app.InstallDirError != null)
                {
                    report.Issues.Add(new AuditIssue("Error", $"{app.Name} ({app.AppId}): unsafe installdir '{app.InstallDir}' — {app.InstallDirError}"));
                }
                else
                {
                    referencedDirs.Add(app.InstallDir);
                    referencedRoots.Add(app.InstallDir.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)[0]);
                }

                string manifestFile = Path.Combine(lib.Path, "steamapps", $"appmanifest_{app.AppId}.acf");
                if (!File.Exists(manifestFile))
                {
                    report.Issues.Add(new AuditIssue("Error", $"{app.Name} ({app.AppId}): manifest file missing at {manifestFile}"));
                    continue;
                }

                Node? manifest;
                try { manifest = VdfReader.ReadFile(manifestFile); }
                catch (Exception ex)
                {
                    report.Issues.Add(new AuditIssue("Error", $"{app.Name} ({app.AppId}): manifest could not be parsed: {ex.Message}"));
                    continue;
                }
                if (manifest == null)
                {
                    report.Issues.Add(new AuditIssue("Error", $"{app.Name} ({app.AppId}): manifest parsed to an empty tree"));
                    continue;
                }

                string? manifestAppId = manifest.GetValue("appid");
                if (manifestAppId != app.AppId.ToString())
                    report.Issues.Add(new AuditIssue("Error", $"{app.Name}: manifest appid field '{manifestAppId}' does not match file name {app.AppId}"));

                if (app.InstallDirError == null && !string.IsNullOrEmpty(app.InstallPath) &&
                    !Directory.Exists(app.InstallPath) && app.IsInstalledState)
                    report.Issues.Add(new AuditIssue("Warning", $"{app.Name} ({app.AppId}): installed manifest has no game folder at {app.InstallPath}"));

                if (!index.HasLibraryId(app.StagingFolder))
                    report.Issues.Add(new AuditIssue("Warning", $"{app.Name} ({app.AppId}): StagingFolder {app.StagingFolder} is not a known library"));

                if (!appLocations.TryGetValue(app.AppId, out var locations))
                    appLocations[app.AppId] = locations = new List<int>();
                locations.Add(lib.LibraryId);
            }

            string commonDir = Path.Combine(lib.Path, "steamapps", "common");
            if (Directory.Exists(commonDir))
            {
                foreach (var dir in Directory.EnumerateDirectories(commonDir))
                {
                    string name = Path.GetFileName(dir);
                    if (!referencedDirs.Contains(name) && !referencedRoots.Contains(name))
                        report.Issues.Add(new AuditIssue("Warning", $"Library {lib.LibraryId}: orphaned game folder without manifest: {name}"));
                }
            }

            string downloadingDir = Path.Combine(lib.Path, "steamapps", "downloading");
            if (Directory.Exists(downloadingDir))
            {
                foreach (var dir in Directory.EnumerateDirectories(downloadingDir))
                {
                    if (!int.TryParse(Path.GetFileName(dir), out int appId) || index.GetAppById(appId) == null)
                        report.Issues.Add(new AuditIssue("Info", $"Library {lib.LibraryId}: stale partial download folder: {Path.GetFileName(dir)}"));
                }
            }
        }

        foreach (var (appId, locations) in appLocations.Where(kv => kv.Value.Count > 1))
            report.Issues.Add(new AuditIssue("Warning", $"App {appId} is listed in multiple libraries: {string.Join(", ", locations)}"));

        if (report.Issues.Count == 0)
            report.Issues.Add(new AuditIssue("Info", "No manifest or library problems found."));
        return report;
    }

    // ------------------------------------------------------------------ Backup helpers

    /// <summary>
    /// Preserves the original .bak forever and rotates timestamped copies (newest 10 kept).
    /// Never overwrites an existing .bak with an already-modified file.
    /// </summary>
    public static void BackupFile(string path, List<string>? log = null)
    {
        if (!File.Exists(path)) return;
        string primary = path + BackupSuffix;
        if (!File.Exists(primary))
        {
            File.Copy(path, primary, overwrite: false);
            log?.Add($"Backup: {primary}");
        }

        string stamped = UniqueBackupName(path, BackupSuffix);
        File.Copy(path, stamped, overwrite: false);
        log?.Add($"Backup: {stamped}");
        PruneRotatedBackups(path);
    }

    public static void CopyManifestBackup(string sourceManifest, string targetManifest, List<string>? log = null)
    {
        string? backup = null;
        if (File.Exists(sourceManifest + BackupSuffix)) backup = sourceManifest + BackupSuffix;
        else
        {
            string dir = Path.GetDirectoryName(sourceManifest) ?? "";
            string prefix = Path.GetFileName(sourceManifest) + ".bak.";
            if (Directory.Exists(dir))
                backup = Directory.EnumerateFiles(dir, prefix + "*")
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
        }
        if (backup == null || File.Exists(targetManifest + BackupSuffix)) return;
        File.Copy(backup, targetManifest + BackupSuffix, overwrite: false);
        log?.Add($"Copied manifest backup to {targetManifest}{BackupSuffix}");
    }

    private static string UniqueBackupName(string path, string suffix) =>
        path + suffix + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N")[..8];

    private static void PruneRotatedBackups(string path)
    {
        try
        {
            string dir = Path.GetDirectoryName(path) ?? "";
            string prefix = Path.GetFileName(path) + BackupSuffix + ".";
            if (!Directory.Exists(dir)) return;
            var old = Directory.EnumerateFiles(dir, prefix + "*")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Skip(MaxRotatedBackups)
                .ToList();
            foreach (var file in old) File.Delete(file);
        }
        catch
        {
            // Rotation is best-effort; never fail the operation for cleanup.
        }
    }

    // ------------------------------------------------------------------ Copy / delete helpers

    /// <summary>Copies to a unique temp directory, verifies, then renames into place. Never deletes an existing target.</summary>
    public static void CopyDirectoryVerified(string source, string target)
    {
        if (Directory.Exists(target) || File.Exists(target))
            throw new IOException($"Target already exists: {target}");
        string parent = Path.GetDirectoryName(target) ?? ".";
        Directory.CreateDirectory(parent);
        string temp = target + ".slf-copy-" + Guid.NewGuid().ToString("N");
        bool tempCreated = false;
        try
        {
            Directory.CreateDirectory(temp);
            tempCreated = true;
            CopyDirectory(source, temp);
            VerifyCopied(source, temp);
            if (Directory.Exists(target)) throw new IOException($"Target appeared during copy: {target}");
            Directory.Move(temp, target);
            tempCreated = false;
        }
        finally
        {
            if (tempCreated)
            {
                try { if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true); } catch { }
            }
        }
    }

    /// <summary>Safe move: copy + verify + rename, then best-effort source delete. Never deletes a pre-existing target.</summary>
    public static void MoveDirectory(string source, string target)
    {
        if (Directory.Exists(target) || File.Exists(target))
            throw new IOException($"Target already exists: {target}");
        CopyDirectoryVerified(source, target);
        try
        {
            Directory.Delete(source, recursive: true);
        }
        catch
        {
            // Target copy is verified; leaving source is safe (duplicate, not data loss).
        }
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var dir in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(source, dir);
            Directory.CreateDirectory(Path.Combine(target, rel));
        }
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(source, file);
            File.Copy(file, Path.Combine(target, rel), overwrite: false);
        }
    }

    private static void VerifyCopied(string source, string target)
    {
        var sourceFiles = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(source, f), f => new FileInfo(f).Length);
        var targetFiles = Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(target, f), f => new FileInfo(f).Length);

        if (sourceFiles.Count != targetFiles.Count)
            throw new IOException($"Copy verification failed: file count {targetFiles.Count} != {sourceFiles.Count}.");
        foreach (var (rel, size) in sourceFiles)
        {
            if (!targetFiles.TryGetValue(rel, out long copied) || copied != size)
                throw new IOException($"Copy verification failed for {rel}.");
        }
    }

    private static void CommitDelete(string directory, List<string> log) =>
        TryDeleteDirectory(directory, "source cleanup", log);

    private static void CommitDeleteFile(string file, List<string> log)
    {
        try
        {
            if (File.Exists(file)) File.Delete(file);
        }
        catch (Exception ex)
        {
            log.Add($"WARNING: could not delete source file {file}: {ex.Message}");
        }
    }

    private static void TryDeleteDirectory(string directory, string label, List<string> log)
    {
        try
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
        catch (Exception ex)
        {
            log.Add($"WARNING: {label} failed for {directory}: {ex.Message}");
        }
    }

    private static void RollbackTarget(string targetManifest, bool created, List<string> log)
    {
        if (!created) return;
        try
        {
            if (File.Exists(targetManifest)) File.Delete(targetManifest);
            if (File.Exists(targetManifest + BackupSuffix)) File.Delete(targetManifest + BackupSuffix);
        }
        catch (Exception ex)
        {
            log.Add($"WARNING: rollback failed for {targetManifest}: {ex.Message}");
        }
    }

    // ------------------------------------------------------------------ VDF helpers

    private static int GetInt(Node root, string key, int fallback = 0) =>
        int.TryParse(root.GetValue(key), out int v) ? v : fallback;

    private static long GetLong(Node root, string key) =>
        long.TryParse(root.GetValue(key), out long v) ? v : 0;

    private static void SetField(Node root, string key, string value)
    {
        var child = root.GetChild(key);
        if (child != null)
        {
            if (child.Children.Count > 0) child.Children[0].Value = value;
            else child.AddChild(new Node(value, TokenType.String, NodeType.PairValue));
            return;
        }
        root.Children.Add(StringNodeFactory.CreatePair(key, value));
    }
}
