namespace SteamLibraryFixer.Core.Models;

/// <summary>Represents a Steam library folder.</summary>
public class SteamLibrary
{
    public int LibraryId { get; set; }
    public string Path { get; set; } = "";
    public string Label { get; set; } = "";
    public long TotalSize { get; set; }
    public long FreeSpaceBytes { get; set; }
    public List<SteamApp> Apps { get; set; } = new();

    public SteamLibrary() { }

    public SteamLibrary(int libraryId, string path)
    {
        LibraryId = libraryId;
        Path = path;
    }

    public static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return unit == 0 ? $"{bytes} B" : $"{value:0.##} {units[unit]}";
    }

    public override string ToString() =>
        FreeSpaceBytes > 0
            ? $"Library {LibraryId}: {Path} ({FormatBytes(FreeSpaceBytes)} free)"
            : $"Library {LibraryId}: {Path}";
}
