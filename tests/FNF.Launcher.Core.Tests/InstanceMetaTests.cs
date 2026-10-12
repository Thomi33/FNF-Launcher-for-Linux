using FNF.Launcher.Models;

namespace FNF.Launcher.Core.Tests;

public class InstanceMetaTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"fnf-meta-{Guid.NewGuid():N}");

    public InstanceMetaTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() { try { Directory.Delete(_tempDir, true); } catch { } }

    [Fact]
    public void SaveWrites_JsonAndLegacyFormats()
    {
        var instanceDir = Path.Combine(_tempDir, "psych-1");
        var meta = new InstanceMeta
        {
            Name = "psych-1",
            EngineId = "psych",
            ExecutablePath = "PsychEngine/PsychEngine"
        };
        meta.Save(instanceDir);

        Assert.True(File.Exists(Path.Combine(instanceDir, "meta.json")));
        var legacy = File.ReadAllText(Path.Combine(instanceDir, InstanceMeta.LegacyFileName));
        Assert.Equal("exepath=Instances/psych-1/PsychEngine/PsychEngine", legacy);
    }

    [Fact]
    public void LoadJson_RoundTrips()
    {
        var instanceDir = Path.Combine(_tempDir, "round");
        new InstanceMeta { Name = "round", EngineId = "psych", ExecutablePath = "PsychEngine" }
            .Save(instanceDir);

        var loaded = InstanceMeta.LoadJson(instanceDir);
        Assert.NotNull(loaded);
        Assert.Equal("psych", loaded!.EngineId);
        Assert.Equal("PsychEngine", loaded.ExecutablePath);
    }

    [Fact]
    public void LoadLegacy_ParsesOriginalFormat_AndFlagsWindowsExe()
    {
        var instanceDir = Path.Combine(_tempDir, "legacy");
        Directory.CreateDirectory(instanceDir);
        File.WriteAllText(Path.Combine(instanceDir, "meta"),
            "exepath=Instances/legacy/PsychEngine/PsychEngine.exe\n");

        var meta = InstanceMeta.LoadLegacy(instanceDir, "legacy");

        Assert.NotNull(meta);
        // La ruta se normaliza a relativa (sin el prefijo Instances/<nombre>/)
        Assert.Equal("PsychEngine/PsychEngine.exe", meta!.ExecutablePath);
        Assert.True(meta.IsWindowsOnly);
    }

    [Fact]
    public void LoadLegacy_AcceptsBackslashPaths()
    {
        var instanceDir = Path.Combine(_tempDir, "legacy2");
        Directory.CreateDirectory(instanceDir);
        File.WriteAllText(Path.Combine(instanceDir, "meta"), "exepath=Instances\\legacy2\\Funkin.exe");

        var meta = InstanceMeta.LoadLegacy(instanceDir, "legacy2");
        Assert.NotNull(meta);
        Assert.Equal("Funkin.exe", meta!.ExecutablePath);
    }

    [Fact]
    public void LoadLegacy_ReturnsNull_WhenFileMissing()
        => Assert.Null(InstanceMeta.LoadLegacy(Path.Combine(_tempDir, "no-existe"), "x"));
}
