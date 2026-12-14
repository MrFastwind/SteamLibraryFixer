namespace SteamLibraryFixer.Core.Models;

/// <summary>Represents a Steam application installed in a library.</summary>
public class SteamApp
{
    public int AppId { get; set; }
    public string Name { get; set; } = "";
    public string InstallDir { get; set; } = "";
    public string ManifestPath { get; set; } = "";
    public bool Installed { get; set; }
    public string InstallPath { get; set; } = "";
    public int LibraryId { get; set; }

    public long SizeOnDisk { get; set; }
    public int StateFlags { get; set; }
    public long BytesToDownload { get; set; }
    public long BytesDownloaded { get; set; }
    public int UpdateResult { get; set; }
    public int StagingFolder { get; set; }

    /// <summary>Non-null when the manifest's installdir is unsafe or malformed.</summary>
    public string? InstallDirError { get; set; }

    /// <summary>Linux compatibility tool configured for this app, when known.</summary>
    public string? CompatTool { get; set; }

    /// <summary>True for Proton / Steam Linux Runtime entries on Linux.</summary>
    public bool IsRuntime { get; set; }

    /// <summary>Heuristic entry classification (game, soundtrack, software, runtime).</summary>
    public AppKind Kind { get; set; } = AppKind.Game;

    public bool IsInstalledState => (StateFlags & 4) != 0;
    public bool IsDownloadingState => (StateFlags & 1024) != 0 || BytesToDownload > BytesDownloaded;

    public override string ToString() => $"{Name} ({AppId})";
}
