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
        // v0.8.6 de FunkinCrew/Funkin no tiene assets (verificado 12/10 y 20/10/2026):
        // el original reventaba con IndexOutOfRange; acá debe ser un error claro.
        // (La entrada está deshabilitada en el catálogo; el test cubre el selector.)
        Assert.Throws<AssetSelectionException>(() => AssetSelector.Select([], Engine("funkin")));
    }

    [Fact]
    public void Codename_SelectsOfficialReleaseLinuxAsset_NotTheUpdaterBinary()
    {
        // Assets reales de Codename v1.0.1 (verificados 20/10/2026). El nombre
        // "Codename.Engine-Linux.zip" debe ganarle a "update-linux" (binario del
        // actualizador) sin depender del orden en que GitHub devuelva los assets.
        ReleaseAssetInfo[] codename =
        [
            new("update-assets.zip", "u0", "a0568dce844fe19ef3a82ac67c6e30fabf5cc59e02d3ae181e2f79bac5b9cf95", 1),
            new("update-linux", "u1", "1280ba23e18e080d7fda0bc1be696ff5584e22cef5e2f62eb6e19f14122166a7", 2),
            new("update-mac", "u2", null, 3),
            new("update-windows.exe", "u3", null, 4),
            new("Codename.Engine-Windows.zip", "u4", null, 5),
            new("Codename.Engine-Linux.zip", "u5", "e342174cc8dc958e6e524e870c8457e78728e675892780b9599e8511d6379703", 6),
            new("Codename.Engine-Mac.zip", "u6", null, 7)
        ];
        var result = AssetSelector.Select(codename, Engine("codename"));
        Assert.Equal("Codename.Engine-Linux.zip", result.Asset.Name);
        Assert.Equal("e342174cc8dc958e6e524e870c8457e78728e675892780b9599e8511d6379703", result.ExpectedSha256);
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
