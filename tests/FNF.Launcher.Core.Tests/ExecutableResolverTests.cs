using System.IO;
using FNF.Launcher.Services;

namespace FNF.Launcher.Core.Tests;

public class ExecutableResolverTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"fnf-elf-{Guid.NewGuid():N}");

    public ExecutableResolverTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() { try { Directory.Delete(_tempDir, true); } catch { } }

    private string CreateFakeElf(string relativePath, long sizeBytes = 512 * 1024)
    {
        var path = Path.Combine(_tempDir, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        stream.Write([0x7F, 0x45, 0x4C, 0x46], 0, 4); // cabecera ELF
        stream.SetLength(sizeBytes);
        return path;
    }

    [Fact]
    public void FindsElf_IgnoringSmallAndNonElfFiles()
    {
        CreateFakeElf("game");
        File.WriteAllText(Path.Combine(_tempDir, "notes.txt"), "no soy un binario");
        CreateFakeElf("peque.bin", sizeBytes: 64 * 1024); // por debajo del mínimo

        var resolved = new ExecutableResolver().Resolve(_tempDir);

        Assert.NotNull(resolved);
        Assert.Equal("game", resolved!.RelativePath);
    }

    [Fact]
    public void PrefersHintedName_OverBiggerUnhintedElf()
    {
        var bigger = CreateFakeElf("libstuff.so", sizeBytes: 2 * 1024 * 1024);
        var hinted = CreateFakeElf(Path.Combine("subdir", "PsychEngine"), sizeBytes: 512 * 1024);

        var resolved = new ExecutableResolver().Resolve(_tempDir, nameHints: ["PsychEngine"]);

        Assert.NotNull(resolved);
        Assert.Contains("PsychEngine", resolved!.RelativePath);
    }

    [Fact]
    public void ReturnsNull_WhenNothingResemblesAnEngine()
    {
        File.WriteAllText(Path.Combine(_tempDir, "readme.md"), "# hola");
        Assert.Null(new ExecutableResolver().Resolve(_tempDir));
    }

    [Fact]
    public void ThrowsWindowsBuild_WhenOnlyExePresent()
    {
        var exePath = Path.Combine(_tempDir, "Funkin.exe");
        using (var stream = File.Create(exePath)) stream.SetLength(512 * 1024);

        Assert.Throws<InstallException>(() => new ExecutableResolver().Resolve(_tempDir));
    }

    [Fact]
    public void DoesNotThrow_WhenThrowOnWindowsBuildIsFalse()
    {
        var exePath = Path.Combine(_tempDir, "Funkin.exe");
        using (var stream = File.Create(exePath)) stream.SetLength(512 * 1024);

        Assert.Null(new ExecutableResolver().Resolve(_tempDir, nameHints: null, throwOnWindowsBuild: false));
    }

    [Fact]
    public void EnsureExecutableBit_SetsExecutePermissions()
    {
        if (!OperatingSystem.IsLinux()) return; // solo probable en Linux

        var path = CreateFakeElf("bin/with-perms");
        ExecutableResolver.EnsureExecutableBit(path);

        var mode = File.GetUnixFileMode(path);
        Assert.True((mode & System.IO.UnixFileMode.UserExecute) != 0);
        Assert.True((mode & System.IO.UnixFileMode.OtherExecute) != 0);
    }
}
