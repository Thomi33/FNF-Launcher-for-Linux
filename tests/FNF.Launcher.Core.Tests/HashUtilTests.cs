using System.IO;
using FNF.Launcher.Util;

namespace FNF.Launcher.Core.Tests;

public class HashUtilTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"fnf-hash-{Guid.NewGuid():N}");

    public HashUtilTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() { try { Directory.Delete(_tempDir, true); } catch { } }

    private string WriteTemp(string content)
    {
        var path = Path.Combine(_tempDir, $"file-{Guid.NewGuid():N}.bin");
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void Sha256File_ComputesKnownDigest()
    {
        // sha256("abc") — vector conocido
        var path = WriteTemp("abc");
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            HashUtil.Sha256File(path));
    }

    [Fact]
    public void VerifySha256_Passes_WithCorrectDigest()
    {
        var path = WriteTemp("abc");
        HashUtil.VerifySha256(path, "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    }

    [Fact]
    public void VerifySha256_Passes_WithGithubDigestPrefix()
    {
        var path = WriteTemp("abc");
        HashUtil.VerifySha256(path, "sha256:BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD");
    }

    [Fact]
    public void VerifySha256_ThrowsOnMismatch()
    {
        var path = WriteTemp("abc");
        Assert.Throws<ChecksumMismatchException>(() =>
            HashUtil.VerifySha256(path, "0000000000000000000000000000000000000000000000000000000000000000"));
    }
}
