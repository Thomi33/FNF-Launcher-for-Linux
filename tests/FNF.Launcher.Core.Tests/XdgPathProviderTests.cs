using FNF.Launcher.Util;

namespace FNF.Launcher.Core.Tests;

public class XdgPathProviderTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), $"fnf-home-{Guid.NewGuid():N}");
    private readonly string _configHome = Path.Combine(Path.GetTempPath(), $"fnf-cfg-{Guid.NewGuid():N}");

    public XdgPathProviderTests()
    {
        Directory.CreateDirectory(_home);
        Directory.CreateDirectory(_configHome);
    }

    public void Dispose()
    {
        try { Directory.Delete(_home, true); } catch { }
        try { Directory.Delete(_configHome, true); } catch { }
    }

    [Fact]
    public void HonorsXdgConfigHome_WhenAbsolute()
    {
        var provider = new XdgPathProvider(configHome: _configHome, homeDirectory: _home);

        Assert.Equal(Path.Combine(_configHome, "fnf-launcher"), provider.ConfigDirectory);
        Assert.Equal(Path.Combine(provider.DataDirectory, "instances"), provider.InstancesDirectory);
        Assert.Equal(Path.Combine(_configHome, "fnf-launcher", "engines"), provider.CustomEnginesDirectory);
        Assert.Equal(Path.Combine(provider.ConfigDirectory, "settings.json"), provider.SettingsFile);
    }

    [Fact]
    public void FallsBackToHomeRelativePaths_WhenXdgEnvUnset()
    {
        var provider = new XdgPathProvider(configHome: null, dataHome: null, cacheHome: null, homeDirectory: _home);

        Assert.Equal(Path.Combine(_home, ".config", "fnf-launcher"), provider.ConfigDirectory);
        Assert.Equal(Path.Combine(_home, ".local", "share", "fnf-launcher"), provider.DataDirectory);
        Assert.Equal(Path.Combine(_home, ".cache", "fnf-launcher"), provider.CacheDirectory);
        Assert.Equal(
            Path.Combine(_home, ".local", "share", "fnf-launcher", "instances"),
            provider.InstancesDirectory);
    }

    [Fact]
    public void IgnoresRelativeXdgValue()
    {
        var provider = new XdgPathProvider(configHome: "relativo/invalido", homeDirectory: _home);
        Assert.Equal(Path.Combine(_home, ".config", "fnf-launcher"), provider.ConfigDirectory);
    }

    [Fact]
    public void Throws_WhenHomeIsUnknown()
        => Assert.Throws<InvalidOperationException>(() => new XdgPathProvider(homeDirectory: ""));

    [Fact]
    public void InstancesDirectory_CanBeOverridden()
    {
        var custom = Path.Combine(_home, "Games");
        var provider = new XdgPathProvider(homeDirectory: _home, instancesDirectory: custom);
        Assert.Equal(custom, provider.InstancesDirectory);
    }
}
