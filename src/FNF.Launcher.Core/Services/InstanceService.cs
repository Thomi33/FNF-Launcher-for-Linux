using System.Diagnostics;
using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Services;

/// <summary>Orquestador de instancias: instalar, listar, importar, renombrar, duplicar, eliminar, mods.</summary>
public sealed class InstanceService
{
    private readonly XdgPathProvider _paths;
    private readonly SettingsService _settings;
    private readonly GitHubReleaseService _releases;
    private readonly DownloadService _downloads;
    private readonly ExtractionService _extractor;
    private readonly ExecutableResolver _resolver;

    public InstanceService(
        XdgPathProvider paths,
        SettingsService settings,
        GitHubReleaseService releases,
        DownloadService downloads,
        ExtractionService extractor,
        ExecutableResolver resolver)
    {
        _paths = paths;
        _settings = settings;
        _releases = releases;
        _downloads = downloads;
        _extractor = extractor;
        _resolver = resolver;
    }

    public string InstancesRoot =>
        _settings.Current.CustomInstancesDirectory is { Length: > 0 } custom
            ? custom
            : _paths.InstancesDirectory;

    public IReadOnlyList<GameInstance> ListInstances()
    {
        if (!Directory.Exists(InstancesRoot)) return [];

        var result = new List<GameInstance>();
        foreach (var dir in Directory.EnumerateDirectories(InstancesRoot).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(dir);
            if (name.StartsWith(".", StringComparison.Ordinal)) continue; // carpetas de staging/ocultas
            try
            {
                var meta = InstanceMeta.LoadJson(dir) ?? InstanceMeta.LoadLegacy(dir, name);
                if (meta is null)
                {
                    var detected = _resolver.Resolve(dir, throwOnWindowsBuild: false);
                    if (detected is null) continue;
                    meta = new InstanceMeta
                    {
                        Name = name,
                        EngineId = "detected",
                        EngineName = "Instancia detectada",
                        ExecutablePath = detected.RelativePath
                    };
                    meta.Save(dir);
                }
                meta.Name = name;
                result.Add(new GameInstance { Name = name, Directory = dir, Meta = meta, IconPath = FindIcon(dir) });
            }
            catch (Exception)
            {
                // Una instancia rota no debe ocultar al resto de la lista.
            }
        }
        return result;
    }

    public async Task<GameInstance> InstallEngineInstanceAsync(
        string rawName,
        EngineDefinition engine,
        IProgress<InstallProgress>? progress = null,
        CancellationToken ct = default)
    {
        var name = InstanceName.ValidateOrThrow(rawName);
        var instanceDir = Path.Combine(InstancesRoot, name);
        if (Directory.Exists(instanceDir))
            throw new InstallException($"Ya existe una instancia llamada '{name}'.");
        if (!engine.IsLinuxSupported)
            throw new InstallException($"'{engine.DisplayName}' no tiene builds Linux; no puede instalarse en este port.");

        Directory.CreateDirectory(InstancesRoot);
        Directory.CreateDirectory(_paths.CacheDirectory);
        var stagingDir = Path.Combine(InstancesRoot, $".staging-{name}-{Guid.NewGuid():N}");
        string? archivePath = null;

        try
        {
            progress?.Report(new InstallProgress(InstallPhase.ResolvingAsset, null, "Buscando la última release…"));
            var release = await _releases.GetLinuxReleaseAsync(engine, ct);

            var archiveExtension = GuessArchiveExtension(release.SelectedAsset.Asset.Name, release.SelectedAsset.DownloadUrl);
            archivePath = Path.Combine(_paths.CacheDirectory, $"install-{Guid.NewGuid():N}{archiveExtension}");

            progress?.Report(new InstallProgress(InstallPhase.Downloading, 0, $"Descargando {release.SelectedAsset.Asset.Name}…"));
            await _downloads.DownloadToFileAsync(release.SelectedAsset.DownloadUrl, archivePath, new DownloadProgressAdapter(progress), ct);

            if (release.SelectedAsset.ExpectedSha256 is { Length: > 0 } expected)
            {
                progress?.Report(new InstallProgress(InstallPhase.Downloading, null, "Verificando checksum…"));
                HashUtil.VerifySha256(archivePath, expected);
            }

            progress?.Report(new InstallProgress(InstallPhase.Extracting, null, "Extrayendo…"));
            _extractor.ExtractArchive(archivePath, stagingDir);

            progress?.Report(new InstallProgress(InstallPhase.ResolvingExecutable, null, "Localizando el ejecutable del engine…"));
            var executable = _resolver.Resolve(stagingDir, engine.ExecutableHints, throwOnWindowsBuild: true, ct)
                ?? throw new InstallException("El archivo descargado no contiene ningún ejecutable Linux.");
            ExecutableResolver.EnsureExecutableBit(executable.FullPath);

            Directory.Move(stagingDir, instanceDir);

            var meta = new InstanceMeta
            {
                Name = name,
                EngineId = engine.Id,
                EngineName = engine.DisplayName,
                ExecutablePath = executable.RelativePath,
                EngineVersion = release.TagName
            };
            meta.Save(instanceDir);

            progress?.Report(new InstallProgress(InstallPhase.Done, 1, "¡Listo!"));
            return new GameInstance { Name = name, Directory = instanceDir, Meta = meta, IconPath = FindIcon(instanceDir) };
        }
        finally
        {
            try { if (archivePath is not null && File.Exists(archivePath)) File.Delete(archivePath); } catch { }
            try { if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, true); } catch { }
        }
    }

    public GameInstance AddExisting(string sourceDirectory, string rawName)
    {
        var name = InstanceName.ValidateOrThrow(rawName);
        if (!Directory.Exists(sourceDirectory))
            throw new InstallException($"Carpeta no encontrada: '{sourceDirectory}'.");
        var target = Path.Combine(InstancesRoot, name);
        if (Directory.Exists(target))
            throw new InstallException($"Ya existe una instancia llamada '{name}'.");

        Directory.CreateDirectory(InstancesRoot);
        CopyDirectory(sourceDirectory, target);

        InstanceMeta meta;
        var executable = _resolver.Resolve(target, nameHints: null, throwOnWindowsBuild: false);
        if (executable is not null)
        {
            ExecutableResolver.EnsureExecutableBit(executable.FullPath);
            meta = new InstanceMeta
            {
                Name = name,
                EngineId = "existing",
                EngineName = "Instancia importada",
                ExecutablePath = executable.RelativePath
            };
        }
        else
        {
            meta = ImportWindowsInstance(target, name);
        }

        meta.Save(target);
        return new GameInstance { Name = name, Directory = target, Meta = meta, IconPath = FindIcon(target) };
    }

    public void Rename(string oldName, string rawNewName)
    {
        var newName = InstanceName.ValidateOrThrow(rawNewName);
        var oldDir = GetInstanceDirectory(oldName);
        var newDir = Path.Combine(InstancesRoot, newName);
        if (Directory.Exists(newDir))
            throw new InstallException($"Ya existe una instancia llamada '{newName}'.");

        Directory.Move(oldDir, newDir);
        var meta = InstanceMeta.LoadJson(newDir) ?? InstanceMeta.LoadLegacy(newDir, newName)
                   ?? new InstanceMeta { EngineId = "unknown", ExecutablePath = string.Empty };
        meta.Name = newName;
        meta.Save(newDir);
    }

    public GameInstance Duplicate(string sourceName, string rawTargetName)
    {
        var targetName = InstanceName.ValidateOrThrow(rawTargetName);
        var sourceDir = GetInstanceDirectory(sourceName);
        var targetDir = Path.Combine(InstancesRoot, targetName);
        if (Directory.Exists(targetDir))
            throw new InstallException($"Ya existe una instancia llamada '{targetName}'.");

        CopyDirectory(sourceDir, targetDir);
        var meta = InstanceMeta.LoadJson(targetDir) ?? InstanceMeta.LoadLegacy(targetDir, targetName)
                   ?? new InstanceMeta { EngineId = "unknown", ExecutablePath = string.Empty };
        meta.Name = targetName;
        meta.Save(targetDir);
        return new GameInstance { Name = targetName, Directory = targetDir, Meta = meta, IconPath = FindIcon(targetDir) };
    }

    public void Delete(string name, bool preferTrash = true)
    {
        var dir = GetInstanceDirectory(name);
        if (preferTrash && TryMoveToTrash(dir))
        {
            for (var i = 0; i < 20 && Directory.Exists(dir); i++)
                Thread.Sleep(100);
            if (!Directory.Exists(dir)) return;
        }
        Directory.Delete(dir, true);
    }

    public void InstallMod(GameInstance instance, string archivePath)
    {
        var modsDir = instance.ModsDirectory;
        Directory.CreateDirectory(modsDir);
        _extractor.ExtractArchive(archivePath, modsDir);
    }

    private static InstanceMeta ImportWindowsInstance(string target, string name)
    {
        var windowsExe = Directory
            .EnumerateFiles(target, "*.exe", SearchOption.AllDirectories)
            .OrderBy(f => f.Count(c => c == Path.DirectorySeparatorChar))
            .ThenBy(f => f.Length)
            .FirstOrDefault();

        if (windowsExe is null)
        {
            try { Directory.Delete(target, true); } catch { }
            throw new InstallException("No se encontró ningún ejecutable (ELF ni .exe) en la carpeta elegida.");
        }

        return new InstanceMeta
        {
            Name = name,
            EngineId = "existing",
            EngineName = "Instancia importada (build Windows)",
            ExecutablePath = Path.GetRelativePath(target, windowsExe).Replace('\\', '/'),
            IsWindowsOnly = true
        };
    }

    private string GetInstanceDirectory(string name)
    {
        InstanceName.ValidateOrThrow(name);
        var dir = Path.Combine(InstancesRoot, name);
        if (!Directory.Exists(dir))
            throw new InstallException($"Instancia '{name}' no encontrada.");
        return dir;
    }

    private static bool TryMoveToTrash(string directory)
    {
        try
        {
            var psi = new ProcessStartInfo("gio", $"trash -- \"{directory}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            return process is not null && process.WaitForExit(5000) && process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static string? FindIcon(string instanceDir)
    {
        try
        {
            var direct = Path.Combine(instanceDir, "icon.png");
            if (File.Exists(direct)) return direct;
            return Directory.EnumerateFiles(instanceDir, "icon.png", SearchOption.AllDirectories).FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private static void CopyDirectory(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.EnumerateFiles(sourceDir))
            File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), overwrite: false);
        foreach (var sub in Directory.EnumerateDirectories(sourceDir))
            CopyDirectory(sub, Path.Combine(targetDir, Path.GetFileName(sub)));
    }

    private static string GuessArchiveExtension(string assetName, string downloadUrl)
    {
        var reference = assetName.Length >= 4 ? assetName : downloadUrl;
        if (reference.EndsWith(".7z", StringComparison.OrdinalIgnoreCase)) return ".7z";
        if (reference.EndsWith(".rar", StringComparison.OrdinalIgnoreCase)) return ".rar";
        return ".zip";
    }

    internal static string FormatBytes(long bytes) => bytes switch
    {
        >= 1024L * 1024 * 1024 => $"{bytes / (double)(1024L * 1024 * 1024):F2} GiB",
        >= 1024 * 1024 => $"{bytes / (double)(1024 * 1024):F1} MiB",
        >= 1024 => $"{bytes / 1024:F0} KiB",
        _ => $"{bytes} B"
    };

    private sealed class DownloadProgressAdapter(IProgress<InstallProgress>? inner) : IProgress<DownloadProgress>
    {
        public void Report(DownloadProgress value)
        {
            if (inner is null) return;
            var total = value.TotalBytes is { } t ? FormatBytes(t) : "?";
            inner.Report(new InstallProgress(
                InstallPhase.Downloading,
                value.Fraction,
                $"{FormatBytes(value.BytesReceived)} / {total}"));
        }
    }
}

