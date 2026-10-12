namespace FNF.Launcher.Models;

/// <summary>
/// Catálogo integrado. Los patrones provienen de los nombres de assets REALES verificados
/// contra la API de GitHub el 12/10/2026 (auditoría, §5.1):
/// - Psych 1.0.4: PsychEngine-Linux.zip
/// - Leather v0.4.2: Linux.Build.zip
/// - JS Engine 1.51.1: FNF-JS-Engine-linux.zip
/// - Doido 3.4.1: DoidoEngine-3.4.1-Linux-x64.zip
/// - Funkin v0.8.6: sin assets (la instalación fallará con un error claro)
/// - Kade/FPS Plus/Denpa: sin builds Linux conocidas hoy → deshabilitados.
/// </summary>
public static class BuiltInEngines
{
    public static readonly IReadOnlyList<EngineDefinition> All =
    [
        new()
        {
            Id = "funkin",
            DisplayName = "Friday Night Funkin' (juego base)",
            RepoOwner = "FunkinCrew",
            RepoName = "Funkin",
            LinuxAssetPatterns = [@"linux.*universal", @"universal.*linux", "linux"],
            AssetExclusions = ["windows", "macos", "mac", "android", "ios", "html5", "web"],
            ExecutableHints = ["funkin"],
            Notes = "VSlice de Funkin' Crew. Si la release más reciente no trae assets, la instalación fallará con un error claro (situación actual de v0.8.6)."
        },
        new()
        {
            Id = "psych",
            DisplayName = "Psych Engine",
            RepoOwner = "ShadowMario",
            RepoName = "FNF-PsychEngine",
            LinuxAssetPatterns = ["linux"],
            AssetExclusions = ["windows", "macos", "mac"],
            ExecutableHints = ["PsychEngine"]
        },
        new()
        {
            Id = "codename",
            DisplayName = "Codename Engine",
            SourceKind = EngineSourceKind.DirectUrl,
            DirectArtifactUrl = "https://nightly.link/CodenameCrew/CodenameEngine/workflows/linux/main/Codename%20Engine.zip",
            ExecutableHints = ["CodenameEngine"],
            Notes = "Nightly Linux del workflow oficial 'linux' de CodenameEngine."
        },
        new()
        {
            Id = "leather",
            DisplayName = "Leather Engine",
            RepoOwner = "Leather128",
            RepoName = "LeatherEngine",
            LinuxAssetPatterns = ["linux"],
            AssetExclusions = ["windows", "macos", "mac"],
            ExecutableHints = ["Leather", "LeatherEngine"]
        },
        new()
        {
            Id = "js-engine",
            DisplayName = "JS Engine",
            RepoOwner = "JordanSantiagoYT",
            RepoName = "FNF-JS-Engine",
            LinuxAssetPatterns = ["linux"],
            AssetExclusions = ["windows", "macos", "mac"],
            ExecutableHints = ["JS-Engine", "JSEngine"]
        },
        new()
        {
            Id = "doido",
            DisplayName = "Doido Engine",
            RepoOwner = "DoidoTeam",
            RepoName = "FNF-Doido-Engine",
            LinuxAssetPatterns = ["linux"],
            AssetExclusions = ["windows", "macos", "mac", "android"],
            ExecutableHints = ["DoidoEngine"]
        },
        new()
        {
            Id = "kade",
            DisplayName = "Kade Engine",
            RepoOwner = "KadeDev",
            RepoName = "Kade-Engine",
            IsLinuxSupported = false,
            Notes = "Upstream no publica builds Linux (solo Windows). Listado como referencia; la instalación está deshabilitada."
        },
        new()
        {
            Id = "fps-plus",
            DisplayName = "FPS Plus",
            RepoOwner = "ThatRozebudDude",
            RepoName = "FPS-Plus-Public",
            IsLinuxSupported = false,
            Notes = "Upstream publica un único archivo (Windows). Listado como referencia; la instalación está deshabilitada."
        },
        new()
        {
            Id = "denpa",
            DisplayName = "Denpa Engine",
            RepoOwner = "UmbratheUmbreon",
            RepoName = "PublicDenpaEngine",
            IsLinuxSupported = false,
            Notes = "El repositorio upstream no tiene release 'latest' en GitHub actualmente. Listado como referencia; la instalación está deshabilitada."
        }
    ];
}
