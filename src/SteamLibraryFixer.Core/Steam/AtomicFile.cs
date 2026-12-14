using System.Text;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Crash-safe file replacement: write a unique temp file in the target directory,
/// flush it to disk, then atomically replace the destination.
/// </summary>
public static class AtomicFile
{
    public static void WriteAllText(string path, string content, Encoding? encoding = null)
    {
        string full = Path.GetFullPath(path);
        string dir = Path.GetDirectoryName(full) ?? ".";
        Directory.CreateDirectory(dir);
        string temp = TempPath(full);
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = (encoding ?? new UTF8Encoding(false)).GetBytes(content);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }
            Replace(temp, full);
        }
        finally
        {
            TryDelete(temp);
        }
    }

    public static void CopyAtomic(string sourceFile, string destinationPath)
    {
        string full = Path.GetFullPath(destinationPath);
        string dir = Path.GetDirectoryName(full) ?? ".";
        Directory.CreateDirectory(dir);
        string temp = TempPath(full);
        try
        {
            File.Copy(sourceFile, temp, overwrite: false);
            // Flush the copy before replacing the live file.
            using (var stream = new FileStream(temp, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                stream.Flush(flushToDisk: true);
            Replace(temp, full);
        }
        finally
        {
            TryDelete(temp);
        }
    }

    public static void MoveAtomic(string sourceFile, string destinationPath)
    {
        string full = Path.GetFullPath(destinationPath);
        Directory.CreateDirectory(Path.GetDirectoryName(full) ?? ".");
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(Path.GetFullPath(sourceFile), full, comparison)) return;
        File.Move(sourceFile, full, overwrite: true);
    }

    private static void Replace(string temp, string destination)
    {
        if (!File.Exists(destination))
        {
            File.Move(temp, destination);
            return;
        }
        try
        {
            File.Replace(temp, destination, destinationBackupFileName: null, ignoreMetadataErrors: true);
        }
        catch (PlatformNotSupportedException)
        {
            File.Move(temp, destination, overwrite: true);
        }
        catch (IOException)
        {
            // Some filesystems do not support Replace; fall back to a same-directory move.
            File.Move(temp, destination, overwrite: true);
        }
    }

    private static string TempPath(string destination) =>
        destination + ".slf-tmp-" + Guid.NewGuid().ToString("N");

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
