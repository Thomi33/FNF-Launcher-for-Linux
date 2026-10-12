using FNF.Launcher.Models;
using FNF.Launcher.Services;

namespace FNF.Launcher.Core.Tests;

/// <summary>
/// Fixtures con los nombres de assets REALES verificados contra la API de GitHub
/// el 12/10/2026 (auditoría §5.1) — incluyendo los casos rotos del launcher original.
/// </summary>
public class AssetSelectorTests
{
    private static readonly ReleaseAssetInfo[] DoidoAssets =
    [
        new("DoidoEngine-3.4.1-Android-arm64v8a-armeabiv7a.apk", "https://x/1", null, 1),
        new("DoidoEngine-3.4.1-Linux-x64.zip", "https://x/2", "fbfbd7e8f014f864230eb158a3f08978d2c6a900c6b9b36819ce9c0623baea53", 2),
        new("DoidoEngine-3.4.1-macOS-arm64.zip", "https://x/3", null, 3),
        new("DoidoEngine-3.4.1-Windows-x64.zip", "https://x/4", null, 4)
    ];

    private static EngineDefinition Engine(string id) => BuiltInEngines.All.First(e => e.Id == id);

    [Fact]
    public void Doido_SelectsLinuxAsset_NotTheBrokenIndexFour()
    {
        // El launcher original usaba Assets[4] → ArgumentOutOfRangeException hoy (4 assets).
        var result = AssetSelector.Select(DoidoAssets, Engine("doido"));
        Assert.Equal("DoidoEngine-3.4.1-Linux-x64.zip", result.Asset.Name);
        Assert.Equal("fbfbd7e8f014f864230eb158a3f08978d2c6a900c6b9b36819ce9c0623baea53", result.ExpectedSha256);
    }

    [Fact]
    public void Psych_SelectsLinuxAsset()
    {
        ReleaseAssetInfo[] psych =
        [
            new("PsychEngine-Linux.zip", "u0", null, 1),
            new("PsychEngine-MacOS.zip", "u1", null, 2),
            new("PsychEngine-Windows32.zip", "u2", null, 3),
            new("PsychEngine-Windows64.zip", "u3", null, 4)
        ];
        Assert.Equal("PsychEngine-Linux.zip", AssetSelector.Select(psych, Engine("psych")).Asset.Name);
    }

    [Fact]
    public void Leather_SelectsLinuxAsset()
    {
        ReleaseAssetInfo[] leather =
        [
            new("Linux.Build.zip", "u0", null, 1),
            new("Mac.Build.zip", "u1", null, 2),
            new("Windows.x32.Build.zip", "u2", null, 3),
            new("Windows.x64.Build.zip", "u3", null, 4)
        ];
        Assert.Equal("Linux.Build.zip", AssetSelector.Select(leather, Engine("leather")).Asset.Name);
    }

    [Fact]
    public void Funkin_CurrentReleaseHasNoAssets_ThrowsClearError()
    {
        // v0.8.6 de FunkinCrew/Funkin no tiene assets (verificado 12/10/2026):
        // el original reventaba con IndexOutOfRange; acá debe ser un error claro.
        Assert.Throws<AssetSelectionException>(() => AssetSelector.Select([], Engine("funkin")));
    }

    [Fact]
    public void IndexOverride_IsValidated_AgainstRealAssetCount()
    {
        var outOfRange = Engine("doido") with { AssetIndexOverride = 4 };
        Assert.Throws<AssetSelectionException>(() => AssetSelector.Select(DoidoAssets, outOfRange));

        var inRange = Engine("doido") with { AssetIndexOverride = 1 };
        Assert.Equal("DoidoEngine-3.4.1-Linux-x64.zip", AssetSelector.Select(DoidoAssets, inRange).Asset.Name);
    }

    [Fact]
    public void NoLinuxAsset_ThrowsWithAvailableNames()
    {
        ReleaseAssetInfo[] windowsOnly = [new("SomeEngine-Windows64.zip", "u0", null, 1)];
        var ex = Assert.Throws<AssetSelectionException>(() => AssetSelector.Select(windowsOnly, Engine("psych")));
        Assert.Contains("SomeEngine-Windows64.zip", ex.Message);
    }
}
