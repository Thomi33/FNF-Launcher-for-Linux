using System.Text.Json;

namespace FNF.Launcher.Models;

/// <summary>
/// Metadatos de una instancia. Se guarda en "meta.json" (formato nuevo) y además se
/// mantiene el archivo "meta" del formato original (exepath=Instances/…), para que la
/// carpeta siga siendo legible por el launcher Windows si algún día se copia.
/// </summary>
public sealed class InstanceMeta
{
    public const string LegacyFileName = "meta";
    public const string JsonFileName = "meta.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public int SchemaVersion { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string EngineId { get; set; } = string.Empty;
    public string? EngineName { get; set; }

    /// <summary>Ruta del binario del engine, relativa a la carpeta de la instancia.</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    public bool IsWindowsOnly { get; set; }
    public string? EngineVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public void Save(string instanceDirectory)
    {
        Directory.CreateDirectory(instanceDirectory);
        File.WriteAllText(Path.Combine(instanceDirectory, JsonFileName), JsonSerializer.Serialize(this, JsonOptions));
        if (ExecutablePath.Length > 0)
        {
            var legacyPath = Path.Combine(instanceDirectory, LegacyFileName);
            File.WriteAllText(legacyPath, $"exepath=Instances/{Name}/{ExecutablePath}");
        }
    }

    public static InstanceMeta? LoadJson(string instanceDirectory)
    {
        var path = Path.Combine(instanceDirectory, JsonFileName);
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<InstanceMeta>(File.ReadAllText(path), JsonOptions); }
        catch { return null; }
    }

    /// <summary>
    /// Lee el formato original ("exepath=Instances/<name>/…"). Normaliza la ruta a
    /// relativa y marca instancias cuyo ejecutable es .exe como Windows-only.
    /// </summary>
    public static InstanceMeta? LoadLegacy(string instanceDirectory, string fallbackName)
    {
        var path = Path.Combine(instanceDirectory, LegacyFileName);
        if (!File.Exists(path)) return null;
        try
        {
            foreach (var raw in File.ReadLines(path))
            {
                var line = raw.Trim();
                if (!line.StartsWith("exepath=", StringComparison.OrdinalIgnoreCase)) continue;
                var exepath = line["exepath=".Length..].Trim().Replace('\\', '/');
                var prefix = $"Instances/{fallbackName}/";
                if (exepath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    exepath = exepath[prefix.Length..];
                return new InstanceMeta
                {
                    Name = fallbackName,
                    EngineId = "legacy",
                    EngineName = "Instancia importada (formato original)",
                    ExecutablePath = exepath,
                    IsWindowsOnly = exepath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                };
            }
            return null;
        }
        catch { return null; }
    }
}
