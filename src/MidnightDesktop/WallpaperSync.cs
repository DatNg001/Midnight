using System.Buffers;
using System.Buffers.Binary;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace MidnightDesktop;

internal sealed class WallpaperSync
{
    private const string ImagePath = "wallpaper/current.png";
    private const string BaseUrl = "https://raw.githubusercontent.com/DatNg001/Midnight/main/";
    private const int MaxManifestBytes = 4096;
    private const int MaxImageBytes = 20 * 1024 * 1024;
    private static readonly HttpClient Client = new();

    internal async Task<bool> UpdateAsync(CancellationToken cancellationToken)
    {
        // The query prevents an intermediate cache from keeping an old manifest indefinitely.
        string manifestUrl = BaseUrl + "wallpaper/current.json?t=" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        byte[] manifestBytes = await DownloadBoundedAsync(manifestUrl, MaxManifestBytes, cancellationToken);
        using JsonDocument document = JsonDocument.Parse(manifestBytes);
        JsonElement root = document.RootElement;
        if (root.GetProperty("schema").GetInt32() != 1 ||
            root.GetProperty("image").GetString() != ImagePath)
            throw new InvalidDataException("GitHub wallpaper manifest is not supported.");
        string digest = root.GetProperty("sha256").GetString() ?? "";
        if (digest.Length != 64 || !digest.All(Uri.IsHexDigit))
            throw new InvalidDataException("GitHub wallpaper digest is invalid.");

        string destination = WallpaperSource.GitHubImagePath;
        if (File.Exists(destination))
        {
            try
            {
                using var existing = File.OpenRead(destination);
                if (string.Equals(Convert.ToHexString(SHA256.HashData(existing)), digest,
                    StringComparison.OrdinalIgnoreCase)) return false;
            }
            catch (Exception ex) { AppLog.Write("Cached image check failed: " + ex.Message); }
        }

        byte[] image = await DownloadBoundedAsync(BaseUrl + ImagePath + "?sha=" + digest,
            MaxImageBytes, cancellationToken);
        ValidatePng(image);
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(image)), digest,
            StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("GitHub wallpaper digest mismatch; retry later.");

        Directory.CreateDirectory(AppLog.DirectoryPath);
        string temporary = destination + ".new";
        try
        {
            await File.WriteAllBytesAsync(temporary, image, cancellationToken);
            File.Move(temporary, destination, true);
        }
        finally
        {
            try { File.Delete(temporary); } catch { }
        }
        AppLog.Write("GitHub wallpaper updated: " + digest[..12]);
        return true;
    }

    private static void ValidatePng(byte[] image)
    {
        ReadOnlySpan<byte> header = [137, 80, 78, 71, 13, 10, 26, 10];
        if (image.Length < 24 || !image.AsSpan(0, 8).SequenceEqual(header))
            throw new InvalidDataException("GitHub wallpaper is not a PNG image.");
        int width = BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(16, 4));
        int height = BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(20, 4));
        if (width < 1 || height < 1 || width > 8192 || height > 8192 ||
            (long)width * height > 33_000_000)
            throw new InvalidDataException("GitHub wallpaper dimensions are unsupported.");
        using var stream = new MemoryStream(image, writable: false);
        using var decoded = Image.FromStream(stream, false, true);
        if (decoded.Width != width || decoded.Height != height)
            throw new InvalidDataException("GitHub wallpaper could not be decoded.");
    }

    private static async Task<byte[]> DownloadBoundedAsync(string url, int limit,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            timeout.Token);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is long length && length > limit)
            throw new InvalidDataException("GitHub wallpaper response is too large.");

        await using Stream source = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var result = new MemoryStream();
        byte[] buffer = ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            while (true)
            {
                int read = await source.ReadAsync(buffer, timeout.Token);
                if (read == 0) break;
                if (result.Length + read > limit)
                    throw new InvalidDataException("GitHub wallpaper response is too large.");
                result.Write(buffer, 0, read);
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
        return result.ToArray();
    }
}
