using System.Security.Cryptography;

namespace FNF.Launcher.Util;

public static class HashUtil
{
    public static string Sha256File(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    /// <summary>
    /// Verifica el sha256 de un archivo descargado. Acepta tanto hex puro como el
    /// formato "sha256:hex" que publica la API de GitHub en el campo "digest".
    /// </summary>
    public static void VerifySha256(string filePath, string expectedHex)
    {
        var expected = expectedHex.Trim();
        if (expected.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            expected = expected["sha256:".Length..];
        expected = expected.Replace(" ", "");

        var actual = Sha256File(filePath);
        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            throw new ChecksumMismatchException(
                $"El checksum de '{Path.GetFileName(filePath)}' no coincide. Esperado {expected}, obtenido {actual}. " +
                "El archivo puede estar corrupto o manipulado; se descartará la instalación.");
    }
}
