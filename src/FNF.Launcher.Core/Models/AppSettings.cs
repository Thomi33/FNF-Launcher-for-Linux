namespace FNF.Launcher.Models;

public sealed class AppSettings
{
    /// <summary>"system" | "dark" | "light"</summary>
    public string Theme { get; set; } = "system";

    /// <summary>Override opcional de la carpeta de instancias (~/…/instances por defecto).</summary>
    public string? CustomInstancesDirectory { get; set; }
}
