namespace FNF.Launcher.Util;

public interface IPathProvider
{
    string AppName { get; }
    string ConfigDirectory { get; }
    string DataDirectory { get; }
    string CacheDirectory { get; }
    string InstancesDirectory { get; }
    string CustomEnginesDirectory { get; }
    string SettingsFile { get; }
}

/// <summary>
/// Resuelve todas las rutas de la aplicación siguiendo la especificación XDG:
/// Config: ~/.config/fnf-launcher — Data: ~/.local/share/fnf-launcher — Cache: ~/.cache/fnf-launcher.
/// Sustituye al modelo del launcher original ("todo junto al binario"), incompatible
/// con instalaciones de sistema (/usr) y con sandboxes.
/// </summary>
public sealed class XdgPathProvider : IPathProvider
{
    public const string AppId = "fnf-launcher";

    public string AppName => AppId;
    public string ConfigDirectory { get; }
    public string DataDirectory { get; }
    public string CacheDirectory { get; }
    public string InstancesDirectory { get; }
    public string CustomEnginesDirectory { get; }
    public string SettingsFile { get; }

    public XdgPathProvider(
        string? configHome = null,
        string? dataHome = null,
        string? cacheHome = null,
        string? homeDirectory = null,
        string? instancesDirectory = null)
    {
        var home = homeDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(home))
            throw new InvalidOperationException("No se pudo determinar el directorio personal del usuario ($HOME).");

        ConfigDirectory = ResolveXdg(configHome ?? Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"), home, ".config");
        DataDirectory = ResolveXdg(dataHome ?? Environment.GetEnvironmentVariable("XDG_DATA_HOME"), home, ".local/share");
        CacheDirectory = ResolveXdg(cacheHome ?? Environment.GetEnvironmentVariable("XDG_CACHE_HOME"), home, ".cache");

        InstancesDirectory = instancesDirectory ?? Path.Combine(DataDirectory, "instances");
        CustomEnginesDirectory = Path.Combine(ConfigDirectory, "engines");
        SettingsFile = Path.Combine(ConfigDirectory, "settings.json");
    }

    private static string ResolveXdg(string? xdgValue, string home, string defaultRelative)
    {
        var root = string.IsNullOrWhiteSpace(xdgValue) || !Path.IsPathRooted(xdgValue)
            ? Path.Combine(home, defaultRelative)
            : xdgValue;
        return Path.Combine(root, AppId);
    }
}
