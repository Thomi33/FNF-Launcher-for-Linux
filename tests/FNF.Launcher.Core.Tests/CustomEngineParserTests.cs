using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Core.Tests;

public class CustomEngineParserTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"fnf-parser-{Guid.NewGuid():N}");

    public CustomEngineParserTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() { try { Directory.Delete(_tempDir, true); } catch { } }

    private string WriteEngine(string fileName, string content)
    {
        var path = Path.Combine(_tempDir, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void ParsesBasicEngine_WithCrLfAndSpaces()
    {
        // Formato del original con CRLF y espacios alrededor de '=' — el parser
        // original dejaba '\r' residual en los valores (CustomEngine.cs:20-38).
        var path = WriteEngine("os-engine.txt",
            "name = OSEngine\r\nrepo=https://github.com/notweuz/FNF-OSEngine\r\nplatformNum=0\r\nexecutable=OS Engine\r\n");

        var result = new CustomEngineParser().Parse(path);

        Assert.Equal("OSEngine", result.Definition.DisplayName);
        Assert.Equal("notweuz", result.Definition.RepoOwner);
        Assert.Equal("FNF-OSEngine", result.Definition.RepoName);
        Assert.Contains("OS Engine", result.Definition.ExecutableHints);
        Assert.Equal(0, result.Definition.AssetIndexOverride);
    }

    [Fact]
    public void NameFallsBackToFileName_AndCommentsAreIgnored()
    {
        var path = WriteEngine("MyEngine.engine", "# comentario\nrepo=owner/name\nexecutable=run\n");
        var result = new CustomEngineParser().Parse(path);
        Assert.Equal("MyEngine", result.Definition.DisplayName);
        Assert.Equal("owner", result.Definition.RepoOwner);
        Assert.Equal("name", result.Definition.RepoName);
    }

    [Fact]
    public void ThrowsWhenExecutableMissing()
    {
        var path = WriteEngine("bad.txt", "repo=owner/name\n");
        Assert.Throws<CustomEngineException>(() => new CustomEngineParser().Parse(path));
    }

    [Fact]
    public void ThrowsWhenNoRepoOrUrl()
    {
        var path = WriteEngine("bad.txt", "executable=run\n");
        Assert.Throws<CustomEngineException>(() => new CustomEngineParser().Parse(path));
    }

    [Fact]
    public void UrlOnlyEngine_UsesDirectArtifact()
    {
        var path = WriteEngine("nightly.txt", "name=NightlyX\nurl=https://nightly.link/o/r/workflows/linux/main/X.zip\nexecutable=X\n");
        var result = new CustomEngineParser().Parse(path);
        Assert.Equal(EngineSourceKind.DirectUrl, result.Definition.SourceKind);
        Assert.Equal("https://nightly.link/o/r/workflows/linux/main/X.zip", result.Definition.DirectArtifactUrl);
    }

    [Fact]
    public void AssetPattern_OverridesPlatformNum()
    {
        var path = WriteEngine("p.txt", "repo=owner/name\nplatformNum=2\nassetPattern=linux.*x64\nexecutable=x\n");
        var result = new CustomEngineParser().Parse(path);
        Assert.Null(result.Definition.AssetIndexOverride);
        Assert.Contains("linux.*x64", result.Definition.LinuxAssetPatterns);
    }

    [Fact]
    public void MalformedLine_ProducesWarning_NotCrash()
    {
        var path = WriteEngine("w.txt", "linea sin igual\nrepo=owner/name\nexecutable=x\n");
        var result = new CustomEngineParser().Parse(path);
        Assert.Contains(result.Warnings, w => w == Loc.L("custom.warn.malformed", "linea sin igual"));
    }
}
