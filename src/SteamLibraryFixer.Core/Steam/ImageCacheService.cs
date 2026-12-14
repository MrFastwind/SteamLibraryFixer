using System.Net;
using System.Text.RegularExpressions;

namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Fetches capsule art from Steam's public CDN and caches it locally.
/// High-quality library capsules are requested first (600x900); header art is a secondary fallback.
/// </summary>
public static class ImageCacheService
{
    private static readonly HttpClient Http = CreateClient();

    public static string GetCacheDir()
    {
        string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(baseDir))
            baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        return Path.Combine(baseDir, "steamlibraryfixer", "cache", "capsules");
    }

    public static string GetCachedCapsulePath(int appId) =>
        Path.Combine(GetCacheDir(), $"{appId}_library_600x900.jpg");

    public static string GetCachedHeaderPath(int appId) =>
        Path.Combine(GetCacheDir(), $"{appId}_header.jpg");

    public static string GetCachedStoreCapsulePath(int appId) =>
        Path.Combine(GetCacheDir(), $"{appId}_capsule_616x353.jpg");

    public static IReadOnlyList<string> GetRemoteCapsuleUrls(int appId) => new[]
    {
        // 2x is the true 600x900 asset; the non-2x endpoint currently returns a 300x450 thumbnail.
        $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{appId}/library_600x900_2x.jpg",
        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900_2x.jpg",
        $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{appId}/library_600x900.jpg",
        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg"
    };

    public static IReadOnlyList<string> GetRemoteHeaderUrls(int appId) => new[]
    {
        $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{appId}/header.jpg",
        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/header.jpg"
    };

    /// <summary>Downloads a high-resolution 600x900 capsule if not cached yet. Returns null when unavailable.</summary>
    public static Task<string?> FetchCapsuleAsync(int appId, CancellationToken cancellationToken = default) =>
        FetchAsync(appId, GetCachedCapsulePath(appId), GetRemoteCapsuleUrls(appId), minWidth: 500, cancellationToken);

    /// <summary>Downloads header art as a secondary fallback when no capsule art exists.</summary>
    public static Task<string?> FetchHeaderAsync(int appId, CancellationToken cancellationToken = default) =>
        FetchAsync(appId, GetCachedHeaderPath(appId), GetRemoteHeaderUrls(appId), minWidth: 0, cancellationToken);

    /// <summary>
    /// Fallback for apps without a 600x900 library capsule: reads the Steam store page and
    /// downloads the hashed 616x353 store capsule, cached locally.
    /// </summary>
    public static async Task<string?> FetchStoreCapsuleAsync(int appId, CancellationToken cancellationToken = default)
    {
        string cached = GetCachedStoreCapsulePath(appId);
        if (File.Exists(cached))
        {
            if (IsValidImageFile(cached, 500) && new FileInfo(cached).Length > 1024) return cached;
            try { File.Delete(cached); } catch { }
        }

        string pageUrl = $"https://store.steampowered.com/app/{appId}/?cc=us&l=english";
        string html;
        try
        {
            using var response = await Http.GetAsync(pageUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            html = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return null;
        }

        string pattern = $@"https://shared\.akamai\.steamstatic\.com/store_item_assets/steam/apps/{appId}/[a-f0-9]+/capsule_616x353\.jpg(?:\?[^""'\s<]*)?";
        var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
        if (!match.Success) return null;

        string imageUrl = WebUtility.HtmlDecode(match.Value);
        return await FetchAsync(appId, cached, new[] { imageUrl }, minWidth: 500, cancellationToken);
    }

    private static async Task<string?> FetchAsync(int appId, string cached, IReadOnlyList<string> urls, int minWidth, CancellationToken cancellationToken)
    {
        if (File.Exists(cached))
        {
            if (IsValidImageFile(cached, minWidth) && new FileInfo(cached).Length > 1024) return cached;
            try { File.Delete(cached); } catch { }
        }

        foreach (var url in urls)
        {
            string temp = cached + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode) continue;
                byte[] bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                if (!HasUsableWidth(bytes, minWidth)) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(cached)!);
                await File.WriteAllBytesAsync(temp, bytes, cancellationToken);
                if (!IsValidImageFile(temp, minWidth)) continue;
                File.Move(temp, cached, overwrite: true);
                return cached;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                // Mirror timed out or failed; try the next one.
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }
        return null;
    }

    private static bool HasUsableWidth(byte[] bytes, int minWidth)
    {
        if (bytes.Length < 512) return false;
        int width = ReadImageWidth(bytes);
        return width > 0 && width >= minWidth;
    }

    private static bool IsValidImageFile(string path, int minWidth)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            return HasUsableWidth(bytes, minWidth);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Reads width from JPEG SOF or PNG IHDR bytes; returns 0 when not a supported image.</summary>
    internal static int ReadImageWidth(byte[] bytes)
    {
        if (bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            if (bytes.Length < 24) return 0;
            return (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        }
        if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8) return 0;

        int pos = 2;
        while (pos + 9 <= bytes.Length)
        {
            if (bytes[pos] != 0xFF)
            {
                pos++;
                continue;
            }
            while (pos < bytes.Length && bytes[pos] == 0xFF) pos++;
            if (pos >= bytes.Length) break;
            byte marker = bytes[pos++];
            if (marker is 0xD8 or 0xD9 or 0x01 || (marker >= 0xD0 && marker <= 0xD7)) continue;
            if (pos + 2 > bytes.Length) break;
            int segmentLength = (bytes[pos] << 8) | bytes[pos + 1];
            bool isSof = marker is (>= 0xC0 and <= 0xC3) or (>= 0xC5 and <= 0xC7) or (>= 0xC9 and <= 0xCB) or (>= 0xCD and <= 0xCF);
            if (isSof)
            {
                if (pos + 7 > bytes.Length) return 0;
                return (bytes[pos + 5] << 8) | bytes[pos + 6];
            }
            if (segmentLength < 2) return 0;
            pos += segmentLength;
        }
        return 0;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("SteamLibraryFixer/1.0");
        return client;
    }
}
