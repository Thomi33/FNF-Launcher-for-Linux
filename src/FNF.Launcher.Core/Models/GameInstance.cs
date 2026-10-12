namespace FNF.Launcher.Models;

public sealed class GameInstance
{
    public required string Name { get; init; }
    public required string Directory { get; init; }
    public required InstanceMeta Meta { get; init; }
    public string? IconPath { get; init; }

    public string ExecutableFullPath => System.IO.Path.Combine(Directory, Meta.ExecutablePath);

    /// <summary>
    /// Carpeta "mods" del engine: la misma semántica que el launcher original
    /// (directorio que contiene al ejecutable + /mods).
    /// </summary>
    public string ModsDirectory
    {
        get
        {
            var exeDir = System.IO.Path.GetDirectoryName(ExecutableFullPath);
            return System.IO.Path.Combine(string.IsNullOrEmpty(exeDir) ? Directory : exeDir, "mods");
        }
    }
}
