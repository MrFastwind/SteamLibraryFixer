using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>Convenience methods for reading Steam VDF and ACF files.</summary>
public static class SteamVdfWrapper
{
    public sealed record LibraryEntry(int LibraryId, string Path);

    public static Node? ReadLibraryFolders(string vdfFile) => VdfReader.ReadFile(vdfFile);

    public static Node? ReadAppManifest(string acfFile) => VdfReader.ReadFile(acfFile);

    public static List<string> ExtractLibraryPaths(Node? libraryFolders)
    {
        var paths = new List<string>();
        if (libraryFolders == null) return paths;
        foreach (var entry in libraryFolders.Children)
        {
            var path = entry.GetValue("path");
            if (!string.IsNullOrEmpty(path)) paths.Add(path);
        }
        return paths;
    }

    public static List<LibraryEntry> ExtractLibraries(Node? libraryFolders)
    {
        var libraries = new List<LibraryEntry>();
        if (libraryFolders == null) return libraries;
        foreach (var entry in libraryFolders.Children)
        {
            if (!int.TryParse(entry.Value, out int libraryId)) continue;
            var path = entry.GetValue("path");
            if (!string.IsNullOrEmpty(path)) libraries.Add(new LibraryEntry(libraryId, path));
        }
        return libraries;
    }

    public static List<string> ExtractAppIds(Node? libraryFolders)
    {
        var appIds = new List<string>();
        if (libraryFolders == null) return appIds;

        foreach (var child in libraryFolders.Children)
        {
            if (!string.Equals("apps", child.Value, StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var appNode in child.Children) appIds.Add(appNode.Value);
            break;
        }

        if (appIds.Count == 0)
        {
            foreach (var libNode in libraryFolders.Children)
            {
                foreach (var child in libNode.Children)
                {
                    if (!string.Equals("apps", child.Value, StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (var appNode in child.Children) appIds.Add(appNode.Value);
                }
            }
        }

        return appIds;
    }

    /// <summary>Returns the library node (numeric key container) from a libraryfolders root.</summary>
    public static Node? FindLibraryNode(Node libraryFoldersRoot, int libraryId)
    {
        foreach (var child in libraryFoldersRoot.Children)
        {
            if (int.TryParse(child.Value, out int id) && id == libraryId)
                return child;
        }
        return null;
    }

    /// <summary>Sets an app id entry in a library node's "apps" map.</summary>
    public static void SetLibraryAppEntry(Node libraryNode, int appId, string size)
    {
        var appsNode = libraryNode.GetChild("apps");
        if (appsNode == null)
        {
            appsNode = StringNodeFactory.CreateContainer("apps");
            libraryNode.AddChild(appsNode);
        }

        string key = appId.ToString();
        foreach (var entry in appsNode.Children)
        {
            if (entry.Value == key)
            {
                if (entry.Children.Count > 0) entry.Children[0].Value = size;
                return;
            }
        }
        appsNode.AddChild(StringNodeFactory.CreatePair(key, size));
    }

    /// <summary>Removes an app id entry from a library node's "apps" map.</summary>
    public static bool RemoveLibraryAppEntry(Node libraryNode, int appId)
    {
        var appsNode = libraryNode.GetChild("apps");
        if (appsNode == null) return false;
        string key = appId.ToString();
        var removed = appsNode.Children.RemoveAll(e => e.Value == key);
        return removed > 0;
    }
}
