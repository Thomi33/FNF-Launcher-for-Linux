using System.Text.Json;
using FNF.Launcher.Models;

namespace FNF.Launcher.Services;

/// <summary>
/// settings.json en ~/.config/fnf-launcher. Escritura atómica (tmp + move) y tolerante
/// a archivos corruptos (regresa a valores por defecto).
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _filePath;

    public AppSettings Current { get; private set; }

    public SettingsService(string settingsFilePath)
    {
        _filePath = settingsFilePath;
        Current = Load(settingsFilePath);
    }

    public void SetTheme(string theme)
    {
        Current.Theme = theme;
        Save();
    }

    public void SetLanguage(string language)
    {
        Current.Language = language;
        Save();
    }

    public void SetCustomInstancesDirectory(string? path)
    {
        Current.CustomInstancesDirectory = string.IsNullOrWhiteSpace(path) ? null : path;
        Save();
    }

    private void Save()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var tmp = _filePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Current, JsonOptions));
        File.Move(tmp, _filePath, overwrite: true);
    }

    private static AppSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }
}
