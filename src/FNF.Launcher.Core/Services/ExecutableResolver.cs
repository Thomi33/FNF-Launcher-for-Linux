namespace FNF.Launcher.Services;

public sealed record ResolvedExecutable(string FullPath, string RelativePath, long SizeBytes);

/// <summary>
/// Encuentra el binario Linux del engine dentro de la instancia: recorre los archivos,
/// descarta los pequeños y comprueba la cabecera ELF (\x7fELF). Prioriza coincidencias
/// por nombre (hints) y menor profundidad. Esto sustituye las rutas de ejecutable
/// codificadas por engine del original (que asumían ".exe").
/// </summary>
public sealed class ExecutableResolver
{
    private const long MinimumBinaryBytes = 128 * 1024;
    private static readonly byte[] ElfMagic = [0x7F, 0x45, 0x4C, 0x46];

    public ResolvedExecutable? Resolve(
        string searchDirectory,
        IReadOnlyList<string>? nameHints = null,
        bool throwOnWindowsBuild = true,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(searchDirectory);
        if (!Directory.Exists(searchDirectory)) return null;
        nameHints ??= [];

        var candidates = new List<Candidate>();
        foreach (var file in Directory.EnumerateFiles(searchDirectory, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var info = new FileInfo(file);
            if (info.Length < MinimumBinaryBytes) continue;
            if (!IsElf(file)) continue;

            var relative = Path.GetRelativePath(searchDirectory, file);
            var depth = relative.Count(c => c == Path.DirectorySeparatorChar);
            var hintMatch = nameHints.Count > 0 &&
                            nameHints.Any(hint => relative.Contains(hint, StringComparison.OrdinalIgnoreCase));
            candidates.Add(new Candidate(depth, hintMatch, info.Length, file, relative));
        }

        if (candidates.Count == 0)
        {
            var hasWindowsExe = Directory
                .EnumerateFiles(searchDirectory, "*.exe", SearchOption.AllDirectories)
                .Any();
            if (hasWindowsExe && throwOnWindowsBuild)
                throw new InstallException(
                    "No se encontró un ejecutable Linux, pero sí archivos .exe: es un build Windows del engine, que no puede ejecutarse nativamente en este port.");
            return null;
        }

        var best = candidates
            .OrderByDescending(c => c.HintMatch)
            .ThenBy(c => c.Depth)
            .ThenByDescending(c => c.Size)
            .First();
        return new ResolvedExecutable(best.FullPath, best.RelativePath, best.Size);
    }

    public static bool IsElf(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4, useAsync: false);
        Span<byte> magic = stackalloc byte[4];
        return stream.Read(magic) == 4 && magic.SequenceEqual(ElfMagic);
    }

    /// <summary>Aplica el bit de ejecución (los zips no siempre lo preservan).</summary>
    public static void EnsureExecutableBit(string filePath)
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsFreeBSD()) return;
        var mode = File.GetUnixFileMode(filePath);
        File.SetUnixFileMode(filePath, mode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }

    private readonly record struct Candidate(int Depth, bool HintMatch, long Size, string FullPath, string RelativePath);
}
