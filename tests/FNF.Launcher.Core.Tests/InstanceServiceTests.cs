using System.IO.Compression;
using FNF.Launcher.Models;
using FNF.Launcher.Services;
using FNF.Launcher.Util;

namespace FNF.Launcher.Core.Tests;

public class InstanceServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"fnf-svc-{Guid.NewGuid():N}");
    private readonly InstanceService _service;
    private readonly XdgPathProvider _paths;

    public InstanceServiceTests()
    {
        Directory.CreateDirectory(_root);
        var configHome = Path.Combine(_root, "config");
        var dataHome = Path.Combine(_root, "data");
        var cacheHome = Path.Combine(_root, "cache");
        _paths = new XdgPathProvider(
            configHome, dataHome, cacheHome,
            homeDirectory: _root,
            instancesDirectory: Path.Combine(dataHome, "fnf-launcher", "instances"));
        var settings = new SettingsService(Path.Combine(configHome, "fnf-launcher", "settings.json"));
        _service = new InstanceService(_paths, settings, new GitHubReleaseService(), new DownloadService(),
            new ExtractionService(), new ExecutableResolver());
    }

    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    private string CreateFakeEngineDir(string parentDir)
    {
        var dir = Path.Combine(parentDir, "engine-src");
        Directory.CreateDirectory(dir);
        var exePath = Path.Combine(dir, "PsychEngine");
        using (var stream = File.Create(exePath))
        {
            stream.Write([0x7F, 0x45, 0x4C, 0x46], 0, 4);
            stream.SetLength(512 * 1024);
        }
        return dir;
    }

    private static string CreateZip(string path, params (string Name, string Content)[] entries)
    {
        using var stream = new FileStream(path, FileMode.Create);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = zip.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }
        return path;
    }

    [Fact]
    public void ListInstances_Empty_WhenDirectoryMissing()
        => Assert.Empty(_service.ListInstances());

    [Fact]
    public void AddExisting_LinuxFolder_CreatesWorkingInstance()
    {
        var source = CreateFakeEngineDir(_root);
        var instance = _service.AddExisting(source, "mi-psych");

        Assert.True(Directory.Exists(Path.Combine(_service.InstancesRoot, "mi-psych")));
        Assert.Equal("PsychEngine", instance.Meta.ExecutablePath);
        Assert.False(instance.Meta.IsWindowsOnly);
        Assert.True(File.Exists(Path.Combine(instance.Directory, "meta.json")));

        var listed = _service.ListInstances();
        Assert.Single(listed);
        Assert.Equal("mi-psych", listed[0].Name);
    }

    [Fact]
    public void AddExisting_WindowsFolder_IsFlaggedWindowsOnly()
    {
        var source = Path.Combine(_root, "windows-src");
        Directory.CreateDirectory(source);
        using (var stream = File.Create(Path.Combine(source, "Funkin.exe"))) stream.SetLength(512 * 1024);

        var instance = _service.AddExisting(source, "desde-win");

        Assert.True(instance.Meta.IsWindowsOnly);
        Assert.Equal("Funkin.exe", instance.Meta.ExecutablePath);
    }

    [Fact]
    public void ListInstances_RecognizesLegacyMetaFormat()
    {
        var dir = Path.Combine(_service.InstancesRoot, "vieja");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "meta"), "exepath=Instances/vieja/PsychEngine/PsychEngine.exe\n");

        var listed = _service.ListInstances();

        Assert.Single(listed);
        Assert.True(listed[0].Meta.IsWindowsOnly);
        Assert.Equal("PsychEngine/PsychEngine.exe", listed[0].Meta.ExecutablePath);
    }

    [Fact]
    public void Rename_MovesDirectory_AndUpdatesBothMetaFiles()
    {
        var source = CreateFakeEngineDir(_root);
        _service.AddExisting(source, "antes");

        _service.Rename("antes", "despues");

        var newDir = Path.Combine(_service.InstancesRoot, "despues");
        Assert.True(Directory.Exists(newDir));
        Assert.False(Directory.Exists(Path.Combine(_service.InstancesRoot, "antes")));
        var legacy = File.ReadAllText(Path.Combine(newDir, "meta"));
        Assert.StartsWith("exepath=Instances/despues/", legacy);
    }

    [Fact]
    public void Duplicate_CopiesEverything()
    {
        var source = CreateFakeEngineDir(_root);
        _service.AddExisting(source, "original");

        var copy = _service.Duplicate("original", "copia");

        Assert.Equal("copia", copy.Name);
        Assert.True(File.Exists(copy.ExecutableFullPath));
        Assert.Equal(2, _service.ListInstances().Count);
    }

    [Fact]
    public void Delete_RemovesTheDirectory()
    {
        var source = CreateFakeEngineDir(_root);
        _service.AddExisting(source, "borrame");

        _service.Delete("borrame", preferTrash: false);

        Assert.False(Directory.Exists(Path.Combine(_service.InstancesRoot, "borrame")));
        Assert.Empty(_service.ListInstances());
    }

    [Fact]
    public void InstallMod_ExtractsIntoEngineModsFolder()
    {
        var source = CreateFakeEngineDir(_root);
        var instance = _service.AddExisting(source, "con-mods");
        var modZip = CreateZip(Path.Combine(_root, "mod.fnf"), ("charts/mi-cancion.json", "{}"));

        _service.InstallMod(instance, modZip);

        var expected = Path.Combine(instance.Directory, "mods", "charts", "mi-cancion.json");
        Assert.True(File.Exists(expected));
    }

    [Fact]
    public async Task InstallEngineInstance_RejectsTraversalName()
    {
        var engine = BuiltInEngines.All.First(e => e.Id == "psych");
        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _service.InstallEngineInstanceAsync("../../escape", engine));
    }

    [Fact]
    public async Task InstallEngineInstance_RejectsUnsupportedEngine()
    {
        var engine = BuiltInEngines.All.First(e => e.Id == "kade");
        await Assert.ThrowsAsync<InstallException>(() =>
            _service.InstallEngineInstanceAsync("no-linux", engine));
    }

    [Fact]
    public async Task InstallEngineInstance_RejectsExistingName_WithoutTouchingNetwork()
    {
        var source = CreateFakeEngineDir(_root);
        _service.AddExisting(source, "ocupado");

        var engine = BuiltInEngines.All.First(e => e.Id == "psych");
        await Assert.ThrowsAsync<InstallException>(() =>
            _service.InstallEngineInstanceAsync("ocupado", engine));
    }

    [Fact]
    public async Task DirectUrlEngine_ResolvesWithoutNetwork()
    {
        // Los engines custom de tipo DirectUrl se resuelven sin tocar la red.
        // (Los built-in como Codename hoy usan GitHub Releases; DirectUrl queda
        // para engines custom, p. ej. un nightly.link propio.)
        var engine = BuiltInEngines.All.First(e => e.Id == "psych") with
        {
            SourceKind = EngineSourceKind.DirectUrl,
            DirectArtifactUrl = "https://example.org/builds/MiEngine-Linux.zip"
        };
        using var releases = new GitHubReleaseService();
        var release = await releases.GetLinuxReleaseAsync(engine);

        Assert.Equal("MiEngine-Linux.zip", release.SelectedAsset.Asset.Name);
        Assert.Equal("https://example.org/builds/MiEngine-Linux.zip", release.SelectedAsset.DownloadUrl);
        Assert.Null(release.SelectedAsset.ExpectedSha256);
    }
}
