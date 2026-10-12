// Arnés de pruebas end-to-end del pipeline de instalación de FNF Launcher Linux.
// Usa los mismos servicios que la UI (InstanceService, GitHubReleaseService, etc.)
// pero en un sandbox aislado, para poder probar descargas y lanzamientos reales
// sin tocar las instancias del usuario.
//
// Uso: fnf-e2e [engineId] [--launch]
//   engineId  : id del catálogo (default: psych)
//   --launch  : tras instalar, lanza el engine 15 segundos y lo termina.

using System.Diagnostics;
using FNF.Launcher.Models;
using FNF.Launcher.Services;
using FNF.Launcher.Util;

var engineId = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "psych";
var launch = args.Contains("--launch");

var sandbox = Path.Combine(Path.GetTempPath(), $"fnf-e2e-{engineId}-{Guid.NewGuid():N}");
Console.WriteLine($"[harness] sandbox: {sandbox}");
Console.WriteLine($"[harness] instancias quedarán en: {Path.Combine(sandbox, "data", "fnf-launcher", "instances")}");

var paths = new XdgPathProvider(
    configHome: Path.Combine(sandbox, "config"),
    dataHome: Path.Combine(sandbox, "data"),
    cacheHome: Path.Combine(sandbox, "cache"),
    homeDirectory: sandbox);

var settings = new SettingsService(paths.SettingsFile);
using var releases = new GitHubReleaseService();
using var downloads = new DownloadService();
var instances = new InstanceService(paths, settings, releases, downloads, new ExtractionService(), new ExecutableResolver());

var catalog = new EngineCatalogService(paths.CustomEnginesDirectory);
var engine = catalog.GetEngines().FirstOrDefault(e => e.Id == engineId);
if (engine is null)
{
    Console.WriteLine($"[harness] ERROR: no existe el engine '{engineId}' en el catálogo.");
    return 2;
}

Console.WriteLine($"[harness] engine: {engine.DisplayName} ({engine.RepoOwner}/{engine.RepoName})");

try
{
    // 0) Inspección de la release (sin descargar): tag, asset elegido, digest.
    var release = await releases.GetLinuxReleaseAsync(engine);
    var digest = release.SelectedAsset.ExpectedSha256 is { Length: > 0 } d ? d[..12] + "…" : "(no publicado por upstream)";
    Console.WriteLine($"[harness] release: {release.TagName} | asset: {release.SelectedAsset.Asset.Name} " +
                      $"({release.SelectedAsset.Asset.SizeBytes / 1024.0 / 1024.0:F0} MiB) | sha256: {digest}");

    // 1) Instalación completa por el pipeline real.
    var progress = new Progress<InstallProgress>(p =>
        Console.WriteLine($"[{p.Phase}] {(p.Fraction is { } f ? $"{f * 100:F0}% — " : "")}{p.Message}"));

    var instance = await instances.InstallEngineInstanceAsync($"e2e-{engineId}", engine, progress);

    Console.WriteLine($"[harness] ✓ instancia creada: {instance.Directory}");

    // 2) Verificaciones de disco.
    var exe = instance.ExecutableFullPath;
    Console.WriteLine($"[harness] exe: {exe}");
    Console.WriteLine($"[harness]   existe:   {File.Exists(exe)}");
    Console.WriteLine($"[harness]   es ELF:   {ExecutableResolver.IsElf(exe)}");
    var mode = File.GetUnixFileMode(exe);
    Console.WriteLine($"[harness]   exec bit: {(mode & UnixFileMode.UserExecute) != 0}");
    Console.WriteLine($"[harness] meta.json: {File.ReadAllText(Path.Combine(instance.Directory, "meta.json")).Replace("\n", " ").Trim()}");
    Console.WriteLine($"[harness] meta legacy: {File.ReadAllText(Path.Combine(instance.Directory, "meta")).TrimEnd()}");
    var listed = instances.ListInstances();
    Console.WriteLine($"[harness] ListInstances: {listed.Count} instancia(s): {string.Join(", ", listed.Select(i => i.Name))}");

    // 3) Lanzamiento real (opcional).
    if (launch && !instance.Meta.IsWindowsOnly)
    {
        var launcher = new EngineLauncher();
        Console.WriteLine("[harness] lanzando el engine (se abrirá la ventana del juego ~15 s)…");
        using var proc = launcher.Start(instance);
        Console.WriteLine($"[harness] PID: {proc.Id}");
        await Task.Delay(TimeSpan.FromSeconds(15));
        var alive = !proc.HasExited;
        Console.WriteLine($"[harness] sigue vivo tras 15 s: {alive}");
        if (alive)
        {
            proc.Kill(entireProcessTree: true);
            proc.WaitForExit(5000);
            Console.WriteLine("[harness] ✓ terminado correctamente para la prueba (el engine corría).");
        }
        else
        {
            Console.WriteLine($"[harness] ✗ el engine se cerró solo. Exit code: {proc.ExitCode}");
        }
    }

    Console.WriteLine("[harness] FIN OK");
    return 0;
}
catch (Exception ex)
{
    Console.WriteLine($"[harness] ✗ ERROR ({ex.GetType().Name}): {ex.Message}");
    Console.WriteLine(ex.StackTrace);
    return 1;
}
