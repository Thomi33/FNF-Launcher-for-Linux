namespace FNF.Launcher.Models;

/// <summary>
/// Parser de engines custom. Compatible con el formato original
/// (name / repo / platformNum / executable) y extendido con:
///   - "url=" para artefactos directos (p. ej. nightly.link)
///   - "assetPattern=" (regex) como alternativa recomendada a platformNum
/// Corrige los defectos del original: hace Trim() (residuos \r con CRLF),
/// ignora comentarios y líneas malformadas, y valida valores obligatorios.
/// </summary>
public sealed class CustomEngineParser
{
    public CustomEngineResult Parse(string filePath)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>();

        foreach (var raw in File.ReadAllLines(filePath))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                warnings.Add($"Línea ignorada (malformada): {line}");
                continue;
            }
            values[line[..separator].Trim()] = line[(separator + 1)..].Trim();
        }

        values.TryGetValue("name", out var name);
        name = name is { Length: > 0 } ? name : Path.GetFileNameWithoutExtension(filePath);

        var hasRepo = values.TryGetValue("repo", out var repo) && repo is { Length: > 0 };
        var hasUrl = values.TryGetValue("url", out var url) && url is { Length: > 0 };
        if (!hasRepo && !hasUrl)
            throw new CustomEngineException($"El engine custom '{name}' necesita una propiedad 'repo' o 'url'.");

        values.TryGetValue("executable", out var executable);
        if (executable is not { Length: > 0 })
            throw new CustomEngineException($"El engine custom '{name}' necesita la propiedad 'executable' (binario del engine, relativo a la instancia).");

        int? platformNum = null;
        if (values.TryGetValue("platformNum", out var platformNumRaw) && int.TryParse(platformNumRaw, out var parsedIndex))
            platformNum = parsedIndex;

        var hasAssetPattern = values.TryGetValue("assetPattern", out var assetPattern) && assetPattern is { Length: > 0 };

        EngineDefinition definition;
        if (hasRepo)
        {
            var (owner, repoName) = ParseRepo(repo!);
            definition = new EngineDefinition
            {
                Id = $"custom:{name}",
                DisplayName = name,
                RepoOwner = owner,
                RepoName = repoName,
                ExecutableHints = [executable],
                LinuxAssetPatterns = hasAssetPattern ? [assetPattern!] : ["linux"],
                AssetExclusions = ["windows", "macos", "mac", "android", "ios", "html5", "web"],
                AssetIndexOverride = hasAssetPattern ? null : platformNum,
                IsCustom = true
            };
            if (!hasAssetPattern && platformNum is null)
                warnings.Add("Sin 'assetPattern': se buscará un asset cuyo nombre contenga 'linux'.");
            if (platformNum is not null && !hasAssetPattern)
                warnings.Add("'platformNum' elige por posición y se rompe si upstream reordena la release; prefiera 'assetPattern'.");
        }
        else
        {
            definition = new EngineDefinition
            {
                Id = $"custom:{name}",
                DisplayName = name,
                SourceKind = EngineSourceKind.DirectUrl,
                DirectArtifactUrl = url!,
                ExecutableHints = [executable],
                IsCustom = true
            };
        }

        return new CustomEngineResult(definition, filePath, warnings);
    }

    private static (string Owner, string Repo) ParseRepo(string repo)
    {
        var cleaned = repo.Trim().TrimEnd('/');
        const string marker = "github.com/";
        var markerIndex = cleaned.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex >= 0) cleaned = cleaned[(markerIndex + marker.Length)..];
        if (cleaned.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) cleaned = cleaned[..^4];
        var parts = cleaned.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
            throw new CustomEngineException($"'repo' debe ser 'owner/name' o una URL de GitHub (obtenido: '{repo}').");
        return (parts[0], parts[1]);
    }
}

public sealed record CustomEngineResult(EngineDefinition Definition, string SourceFile, IReadOnlyList<string> Warnings);
