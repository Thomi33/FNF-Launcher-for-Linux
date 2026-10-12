using SharpCompress.Archives;
using SharpCompress.Common;

namespace FNF.Launcher.Services;

/// <summary>
/// Extracción in-process con SharpCompress. El formato (zip/7z/rar) se detecta por
/// contenido, no por extensión, así que los mods ".fnf" (zips renombrados) funcionan
/// igual. Sustituye la invocación externa de 7za.exe del original y agrega una guardia
/// explícita contra "zip-slip" (entradas que escapan del directorio de destino).
/// </summary>
public sealed class ExtractionService
{
    public void ExtractArchive(string archivePath, string destinationDirectory)
    {
        ArgumentNullException.ThrowIfNull(archivePath);
        ArgumentNullException.ThrowIfNull(destinationDirectory);
        if (!File.Exists(archivePath))
            throw new ExtractionException($"Archivo no encontrado: '{archivePath}'.");

        var destinationRoot = Path.GetFullPath(destinationDirectory);
        Directory.CreateDirectory(destinationRoot);

        IArchive archive;
        try
        {
            archive = ArchiveFactory.OpenArchive(archivePath);
        }
        catch (Exception ex)
        {
            throw new ExtractionException(
                $"No se pudo abrir '{Path.GetFileName(archivePath)}' como zip/7z/rar: {ex.Message}", ex);
        }

        using (archive)
        {
            // 1) Validar TODAS las entradas antes de escribir nada en disco.
            foreach (var entry in archive.Entries)
            {
                if (entry.IsDirectory) continue;
                var key = entry.Key;
                if (string.IsNullOrEmpty(key)) continue;

                var fullTarget = Path.GetFullPath(Path.Combine(destinationRoot, key));
                if (!fullTarget.StartsWith(destinationRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    throw new ExtractionException(
                        $"Se bloqueó la entrada insegura '{key}' del archivo (apunta fuera del directorio de extracción).");
            }

            // 2) Extraer. SharpCompress valida además los CRC de las entradas cuando hay metadata.
            try
            {
                archive.WriteToDirectory(destinationRoot, new ExtractionOptions { Overwrite = true, ExtractFullPath = true });
            }
            catch (ExtractionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ExtractionException($"Error extrayendo '{Path.GetFileName(archivePath)}': {ex.Message}", ex);
            }
        }
    }
}

