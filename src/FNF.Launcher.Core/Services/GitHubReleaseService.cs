using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using FNF.Launcher.Models;

namespace FNF.Launcher.Services;

/// <summary>
/// Consulta la última release de GitHub (API REST pública con HttpClient) y selecciona
/// el asset Linux. Se usa REST directo en lugar de Octokit para poder leer el campo
/// "digest" (sha256) de los assets, que el launcher original no verificaba.
/// </summary>
public sealed class GitHubReleaseService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;

    public GitHubReleaseService(string productName = "fnf-launcher-linux/0.1")
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri("https://api.github.com/"),
            Timeout = TimeSpan.FromSeconds(30)
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(productName);
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public async Task<GitHubReleaseInfo> GetLinuxReleaseAsync(EngineDefinition engine, CancellationToken ct = default)
    {
        if (engine.SourceKind == EngineSourceKind.DirectUrl)
        {
            var url = engine.DirectArtifactUrl
                      ?? throw new EngineSourceException($"El engine custom '{engine.DisplayName}' no tiene URL configurada.");
            var name = TryGetFileName(url) ?? "artifact.zip";
            var asset = new ReleaseAssetInfo(name, url, null, 0);
            return new GitHubReleaseInfo("(nightly)", $"Artefacto: {name}", new SelectedAsset(asset, url, null));
        }

        if (engine.RepoOwner is null || engine.RepoName is null)
            throw new EngineSourceException($"El engine '{engine.DisplayName}' no tiene repositorio de GitHub configurado.");

        var apiUrl = $"repos/{Uri.EscapeDataString(engine.RepoOwner)}/{Uri.EscapeDataString(engine.RepoName)}/releases/latest";
        using var response = await _http.GetAsync(apiUrl, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new EngineSourceException(
                $"'{engine.RepoOwner}/{engine.RepoName}' no tiene una release 'latest' en GitHub " +
                "(el repositorio pudo moverse o eliminarse, o no tiene releases estables).");
        if (!response.IsSuccessStatusCode)
            throw new EngineSourceException($"Error de la API de GitHub ({(int)response.StatusCode}) consultando '{engine.RepoOwner}/{engine.RepoName}'.");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var dto = await JsonSerializer.DeserializeAsync<GitHubReleaseDto>(stream, JsonOptions, ct)
                  ?? throw new EngineSourceException($"Respuesta vacía de la API de GitHub para '{engine.RepoOwner}/{engine.RepoName}'.");

        var assets = (dto.Assets ?? [])
            .Select(a => new ReleaseAssetInfo(
                a.Name ?? string.Empty,
                a.BrowserDownloadUrl ?? a.Url ?? string.Empty,
                ParseDigest(a.Digest),
                a.Size ?? 0))
            .ToList();

        var selected = AssetSelector.Select(assets, engine);
        return new GitHubReleaseInfo(dto.TagName ?? "(desconocido)", dto.Name ?? dto.TagName ?? string.Empty, selected);
    }

    private static string? ParseDigest(string? digest)
    {
        if (string.IsNullOrEmpty(digest)) return null;
        const string prefix = "sha256:";
        return digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? digest[prefix.Length..].ToLowerInvariant()
            : null;
    }

    private static string? TryGetFileName(string url)
    {
        try
        {
            var uri = new Uri(url);
            var name = Path.GetFileName(uri.AbsolutePath);
            return string.IsNullOrEmpty(name) ? null : Uri.UnescapeDataString(name);
        }
        catch
        {
            return null;
        }
    }

    private sealed class GitHubReleaseDto
    {
        [JsonPropertyName("tag_name")] public string? TagName { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("assets")] public List<GitHubAssetDto>? Assets { get; set; }
    }

    private sealed class GitHubAssetDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("browser_download_url")] public string? BrowserDownloadUrl { get; set; }
        [JsonPropertyName("url")] public string? Url { get; set; }
        [JsonPropertyName("digest")] public string? Digest { get; set; }
        [JsonPropertyName("size")] public long? Size { get; set; }
    }

    public void Dispose() => _http.Dispose();
}
