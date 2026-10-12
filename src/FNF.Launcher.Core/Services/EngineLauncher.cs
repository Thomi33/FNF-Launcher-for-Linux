using System.ComponentModel;
using System.Diagnostics;
using FNF.Launcher.Models;

namespace FNF.Launcher.Services;

/// <summary>
/// Lanza engines nativos de Linux. Los .exe (instancias Windows-only) se rechazan
/// con un mensaje claro — este port no usa Wine.
/// </summary>
public sealed class EngineLauncher
{
    public Process Start(GameInstance instance)
    {
        if (instance.Meta.IsWindowsOnly)
            throw new EngineLaunchException(
                "Esta instancia apunta a un ejecutable Windows (.exe) y no puede ejecutarse nativamente en Linux. " +
                "Este port no usa Wine; instala la versión Linux del engine.");
        if (string.IsNullOrEmpty(instance.Meta.ExecutablePath))
            throw new EngineLaunchException("La instancia no tiene configurado ningún ejecutable.");

        var fullPath = instance.ExecutableFullPath;
        if (!File.Exists(fullPath))
            throw new EngineLaunchException($"Ejecutable no encontrado: '{fullPath}'.");

        ExecutableResolver.EnsureExecutableBit(fullPath);
        try
        {
            var psi = new ProcessStartInfo(fullPath)
            {
                WorkingDirectory = Path.GetDirectoryName(fullPath) ?? instance.Directory,
                UseShellExecute = false
            };
            return Process.Start(psi) ?? throw new EngineLaunchException("No se pudo iniciar el proceso.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is 8 or 13 or 26 or 40)
        {
            throw new EngineLaunchException(
                $"El sistema operativo se negó a ejecutar el engine ({ex.Message}). " +
                "Puede faltarle el bit de ejecución o ser un formato incompatible.", ex);
        }
        catch (Exception ex)
        {
            throw new EngineLaunchException(ex.Message, ex);
        }
    }

    public void OpenDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            throw new EngineLaunchException($"Carpeta no encontrada: '{directory}'.");
        Process.Start(new ProcessStartInfo("xdg-open", $"\"{directory}\"") { UseShellExecute = false });
    }
}
