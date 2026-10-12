using System.Text.RegularExpressions;
using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Services;

/// <summary>
/// Elige el asset Linux de una release por coincidencia de nombre (regex en orden),
/// nunca por índice fijo — el mecanismo del original (Assets[N]) ya está roto hoy para
/// Funkin/Doido/Denpa según la auditoría. Un índice solo se usa como override explícito
/// de un engine custom (platformNum), validando el rango real.
/// </summary>
public static class AssetSelector
{
    public static SelectedAsset Select(IReadOnlyList<ReleaseAssetInfo> assets, EngineDefinition engine)
    {
        if (assets.Count == 0)
            throw new AssetSelectionException(
                Loc.L("err.no_assets", engine.DisplayName));

        if (engine.AssetIndexOverride is int index)
        {
            if (index < 0 || index >= assets.Count)
                throw new AssetSelectionException(
                    Loc.L("err.index_out_of_range", index, assets.Count, assets.Count - 1));
            return ToSelected(assets[index]);
        }

        foreach (var pattern in engine.LinuxAssetPatterns)
        {
            var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            foreach (var asset in assets)
            {
                if (!regex.IsMatch(asset.Name)) continue;
                if (engine.AssetExclusions.Any(exclusion => asset.Name.Contains(exclusion, StringComparison.OrdinalIgnoreCase)))
                    continue;
                return ToSelected(asset);
            }
        }

        throw new AssetSelectionException(
            Loc.L("err.no_linux_asset", engine.DisplayName, string.Join(", ", assets.Select(a => a.Name))));
    }

    private static SelectedAsset ToSelected(ReleaseAssetInfo asset) =>
        new(asset,
            asset.BrowserDownloadUrl is { Length: > 0 } url
                ? url
                : throw new AssetSelectionException(Loc.L("err.no_download_url", asset.Name)),
            asset.Sha256Hex);
}
