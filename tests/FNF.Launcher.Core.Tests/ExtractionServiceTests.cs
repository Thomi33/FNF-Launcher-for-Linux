using System.IO.Compression;
using FNF.Launcher.Services;

namespace FNF.Launcher.Core.Tests;

public class ExtractionServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"fnf-extract-{Guid.NewGuid():N}");

    public ExtractionServiceTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() { try { Directory.Delete(_tempDir, true); } catch { } }

    private string CreateZip(string fileName, params (string EntryName, string Content)[] entries)
    {
        var path = Path.Combine(_tempDir, fileName);
        using var stream = new FileStream(path, FileMode.Create);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
        foreach (var (entryName, content) in entries)
        {
            var entry = zip.CreateEntry(entryName);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }
        return path;
    }

    [Fact]
    public void ExtractsZip_WithNestedPaths()
    {
        var zipPath = CreateZip("normal.zip", ("data/song.txt", "beep"), ("readme.txt", "hola"));
        var destination = Path.Combine(_tempDir, "out1");

        new ExtractionService().ExtractArchive(zipPath, destination);

        Assert.Equal("beep", File.ReadAllText(Path.Combine(destination, "data", "song.txt")));
        Assert.Equal("hola", File.ReadAllText(Path.Combine(destination, "readme.txt")));
    }

    [Fact]
    public void BlocksZipSlip_EntriesEscapingDestination()
    {
        var zipPath = CreateZip("slip.zip", ("../slipped.txt", "malicious"));
        var destination = Path.Combine(_tempDir, "out2");
        var service = new ExtractionService();

        Assert.Throws<ExtractionException>(() => service.ExtractArchive(zipPath, destination));
        Assert.False(File.Exists(Path.Combine(_tempDir, "slipped.txt")));
    }

    [Fact]
    public void FnfFiles_AreTreatedAsZip()
    {
        var zipPath = CreateZip("mod.fnf", ("charts/song.json", "{}"));
        var destination = Path.Combine(_tempDir, "out3");

        new ExtractionService().ExtractArchive(zipPath, destination);

        Assert.True(File.Exists(Path.Combine(destination, "charts", "song.json")));
    }

    [Fact]
    public void UnsupportedFormat_Throws()
    {
        var tarPath = Path.Combine(_tempDir, "fake.tar");
        File.WriteAllText(tarPath, "no es un tar");
        Assert.Throws<ExtractionException>(() =>
            new ExtractionService().ExtractArchive(tarPath, Path.Combine(_tempDir, "out4")));
    }

    [Fact]
    public void MissingArchive_Throws()
        => Assert.Throws<ExtractionException>(() =>
            new ExtractionService().ExtractArchive(Path.Combine(_tempDir, "no.zip"), Path.Combine(_tempDir, "out5")));
}
