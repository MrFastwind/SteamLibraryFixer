namespace SteamLibraryFixer.Core.Steam;

/// <summary>
/// Fetches high-quality Steam library capsules from Steam's public CDN and caches them
/// in the application's local data folder. Falls back to the alternate CDN host.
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

    public static IReadOnlyList<string> GetRemoteCapsuleUrls(int appId) => new[]
    {
        $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{appId}/library_600x900.jpg",
        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg",
        $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{appId}/header.jpg",
        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/header.jpg"
    };

    /// <summary>Downloads a capsule if not cached yet. Returns null when unavailable.</summary>
    public static async Task<string?> FetchCapsuleAsync(int appId, CancellationToken cancellationToken = default)
    {
        string cached = GetCachedCapsulePath(appId);
        if (File.Exists(cached))
        {
            if (IsValidImageFile(cached) && new FileInfo(cached).Length > 1024) return cached;
            try { File.Delete(cached); } catch { }
        }

        foreach (var url in GetRemoteCapsuleUrls(appId))
        {
            string temp = cached + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode) continue;
                byte[] bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                if (!LooksLikeImage(bytes)) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(cached)!);
                await File.WriteAllBytesAsync(temp, bytes, cancellationToken);
                if (!IsValidImageFile(temp)) continue;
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

    private static bool LooksLikeImage(byte[] bytes)
    {
        if (bytes.Length < 512) return false;
        // JPEG or PNG magic.
        return (bytes[0] == 0xFF && bytes[1] == 0xD8) ||
               (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47);
    }

    private static bool IsValidImageFile(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[8];
            int read = stream.Read(header);
            if (read < 4) return false;
            return (header[0] == 0xFF && header[1] == 0xD8) ||
                   (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47);
        }
        catch
        {
            return false;
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("SteamLibraryFixer/1.0");
        return client;
    }
}
