namespace FNF.Launcher.Models;

public enum EngineSourceKind
{
    /// <summary>Última release de GitHub; el asset se elige por coincidencia de nombre.</summary>
    GitHubLatestRelease,

    /// <summary>URL directa a un artefacto (p. ej. nightly.link de un workflow).</summary>
    DirectUrl
}

/// <summary>
/// Definición declarativa de un engine. Sustituye a los índices de asset codificados
/// del launcher original (Form1.cs:495-580), que se rompen cada vez que upstream
/// reordena los assets de una release.
/// </summary>
public sealed record EngineDefinition
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }

    public string? RepoOwner { get; init; }
    public string? RepoName { get; init; }
    public EngineSourceKind SourceKind { get; init; } = EngineSourceKind.GitHubLatestRelease;
    public string? DirectArtifactUrl { get; init; }

    /// <summary>Regex (case-insensitive) probadas en orden para hallar el asset Linux.</summary>
    public IReadOnlyList<string> LinuxAssetPatterns { get; init; } = [];

    /// <summary>Subcadenas que descartan un asset (windows, macos, android…).</summary>
    public IReadOnlyList<string> AssetExclusions { get; init; } = [];

    /// <summary>Nombres que ayudan a ubicar el binario del engine dentro del archivo extraído.</summary>
    public IReadOnlyList<string> ExecutableHints { get; init; } = [];

    /// <summary>
    /// Selección posicional heredada del formato original (platformNum). Solo la usa
    /// un engine custom que no define assetPattern; se valida contra el rango real.
    /// </summary>
    public int? AssetIndexOverride { get; init; }

    public bool IsLinuxSupported { get; init; } = true;
    public bool IsCustom { get; init; }
    /// <summary>Clave de localización (Loc) con la nota del engine (p. ej. "engine.note.kade").</summary>
    public string? NoteKey { get; init; }
}
