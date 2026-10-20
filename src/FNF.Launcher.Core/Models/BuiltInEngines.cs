namespace FNF.Launcher.Models;

/// <summary>
/// Catálogo integrado. Los patrones provienen de los nombres de assets REALES verificados
/// contra la API de GitHub el 12/10/2026 y re-verificados el 20/10/2026 (auditorías §5):
/// - Psych 1.0.4: PsychEngine-Linux.zip (sin digest; GitHub no lo publica para esa release)
/// - Leather v0.4.2: Linux.Build.zip (release de 2022; ver engine.note.leather)
/// - JS Engine 1.51.1: FNF-JS-Engine-linux.zip (con digest sha256)
/// - Doido 3.4.1: DoidoEngine-3.4.1-Linux-x64.zip (con digest sha256)
/// - Codename v1.0.1: Codename.Engine-Linux.zip (con digest sha256) — release oficial;
///   el nightly.link anterior quedó obsoleto desde que upstream publica releases.
/// - Funkin v0.8.6: release sin assets (distribuyen vía itch.io) → deshabilitado
///   con estado claro, no un intento que siempre falla.
/// - Kade/FPS Plus/Denpa: sin builds Linux conocidas → deshabilitados.
/// El autor original confirmó (20/10/2026, issues/11) que las entradas del launcher
/// Windows no están sincronizadas con los engines: este catálogo se mantiene aparte.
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
            // v0.8.6 (verificado 20/10/2026) publica release SIN assets: el juego se
            // distribuye por itch.io. Deshabilitado para no simular una descarga imposible.
            IsLinuxSupported = false,
            NoteKey = "engine.note.funkin"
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
            RepoOwner = "CodenameCrew",
            RepoName = "CodenameEngine",
            // Release oficial v1.0.1 (verificado 20/10/2026): Codename.Engine-Linux.zip,
            // con digest sha256. El patrón específico evita elegir el binario del
            // actualizador "update-linux" si el orden de assets cambia alguna vez.
            LinuxAssetPatterns = [@"engine.*linux", "linux"],
            AssetExclusions = ["windows", "macos", "mac"],
            ExecutableHints = ["CodenameEngine"],
            NoteKey = "engine.note.codename"
        },
        new()
        {
            Id = "leather",
            DisplayName = "Leather Engine",
            RepoOwner = "Leather128",
            RepoName = "LeatherEngine",
            LinuxAssetPatterns = ["linux"],
            AssetExclusions = ["windows", "macos", "mac"],
            ExecutableHints = ["Leather", "LeatherEngine"],
            NoteKey = "engine.note.leather"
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
            NoteKey = "engine.note.kade"
        },
        new()
        {
            Id = "fps-plus",
            DisplayName = "FPS Plus",
            RepoOwner = "ThatRozebudDude",
            RepoName = "FPS-Plus-Public",
            IsLinuxSupported = false,
            NoteKey = "engine.note.fps_plus"
        },
        new()
        {
            Id = "denpa",
            DisplayName = "Denpa Engine",
            RepoOwner = "UmbratheUmbreon",
            RepoName = "PublicDenpaEngine",
            IsLinuxSupported = false,
            NoteKey = "engine.note.denpa"
        }
    ];
}
