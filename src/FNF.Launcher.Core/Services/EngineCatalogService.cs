using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Services;

/// <summary>
/// Catálogo: engines integrados + customs de ~/.config/fnf-launcher/engines/.
/// Los archivos malformados no tumban la app: se acumulan en Warnings para
/// mostrarlos en la UI.
/// </summary>
public sealed class EngineCatalogService
{
    private readonly string? _customEnginesDirectory;

    public List<string> Warnings { get; } = [];

    public EngineCatalogService(string? customEnginesDirectory)
        => _customEnginesDirectory = customEnginesDirectory;

    public IReadOnlyList<EngineDefinition> GetEngines()
    {
        var engines = BuiltInEngines.All.ToList();
        if (_customEnginesDirectory is null) return engines;

        try
        {
            Directory.CreateDirectory(_customEnginesDirectory);
            foreach (var file in Directory.EnumerateFiles(_customEnginesDirectory))
            {
                var extension = Path.GetExtension(file).ToLowerInvariant();
                if (extension is not (".txt" or ".ini" or ".engine")) continue;
                try
                {
                    engines.Add(new CustomEngineParser().Parse(file).Definition);
                }
                catch (CustomEngineException ex)
                {
                    Warnings.Add(Loc.L("catalog.warn_skipped", Path.GetFileName(file), ex.Message));
                }
            }
        }
        catch (Exception ex)
        {
            Warnings.Add(Loc.L("catalog.warn_scan", ex.Message));
        }

        return engines;
    }
}
