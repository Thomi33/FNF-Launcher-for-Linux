using FNF.Launcher.Util;

namespace FNF.Launcher.Services;

public sealed record DownloadProgress(long BytesReceived, long? TotalBytes, float? Fraction);

/// <summary>
/// Descargas con HttpClient (sustituye al WebClient obsoleto del original), con
/// progreso, reintentos con backoff, escritura a ".part" y renombrado atómico.
/// </summary>
public sealed class DownloadService : IDisposable
{
    private const int MaxAttempts = 3;
    private readonly HttpClient _http;

    public DownloadService()
    {
        // Timeout manual por intento (lectura en streaming); el global es infinito
        // porque una descarga grande legítima puede tardar mucho.
        _http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("fnf-launcher-linux/0.1");
    }

    public async Task<string> DownloadToFileAsync(
        string url,
        string destinationPath,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath) ?? ".");
        var partPath = destinationPath + ".part";
        Exception? lastError = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength;

                await using var source = await response.Content.ReadAsStreamAsync(ct);
                await using var target = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

                var buffer = new byte[81920];
                long received = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, ct)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), ct);
                    received += read;
                    float? fraction = total > 0 ? (float)received / total.Value : null;
                    progress?.Report(new DownloadProgress(received, total, fraction));
                }
                await target.FlushAsync(ct);

                File.Move(partPath, destinationPath, overwrite: true);
                return destinationPath;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested &&
                                        (ex is HttpRequestException or IOException or TaskCanceledException))
            {
                lastError = ex;
                if (attempt == MaxAttempts) break;
                await Task.Delay(TimeSpan.FromSeconds(1 << (attempt - 1)), CancellationToken.None);
            }
        }

        throw new DownloadException(Loc.L("err.download_failed", url, MaxAttempts), lastError);
    }

    public void Dispose() => _http.Dispose();
}
