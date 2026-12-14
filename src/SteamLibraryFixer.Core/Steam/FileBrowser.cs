using System.Diagnostics;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>Opens folders in the OS file manager and invokes Steam URLs.</summary>
public static class FileBrowser
{
    public static bool OpenFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return false;
        try
        {
            var psi = OperatingSystem.IsWindows()
                ? new ProcessStartInfo("explorer.exe") { UseShellExecute = true }
                : OperatingSystem.IsMacOS()
                    ? new ProcessStartInfo("open") { UseShellExecute = true }
                    : new ProcessStartInfo("xdg-open") { UseShellExecute = true };
            psi.ArgumentList.Add(path);
            Process.Start(psi);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

public static class SteamUris
{
    public static string ValidateApp(int appId) => $"steam://validate/{appId}";
    public static string RunApp(int appId) => $"steam://rungameid/{appId}";
    public static string InstallApp(int appId) => $"steam://install/{appId}";

    public static bool OpenUri(string uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
