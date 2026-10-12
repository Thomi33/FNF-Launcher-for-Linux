using System.ComponentModel;
using System.Diagnostics;
using FNF.Launcher.Models;
using FNF.Launcher.Util;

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
            throw new EngineLaunchException(Loc.L("err.win_exe_instance"));
        if (string.IsNullOrEmpty(instance.Meta.ExecutablePath))
            throw new EngineLaunchException(Loc.L("err.no_exe_configured"));

        var fullPath = instance.ExecutableFullPath;
        if (!File.Exists(fullPath))
            throw new EngineLaunchException(Loc.L("err.exe_missing", fullPath));

        ExecutableResolver.EnsureExecutableBit(fullPath);
        try
        {
            var psi = new ProcessStartInfo(fullPath)
            {
                WorkingDirectory = Path.GetDirectoryName(fullPath) ?? instance.Directory,
                UseShellExecute = false
            };
            return Process.Start(psi) ?? throw new EngineLaunchException(Loc.L("err.process_null"));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is 8 or 13 or 26 or 40)
        {
            throw new EngineLaunchException(
                Loc.L("err.os_refused", ex.Message), ex);
        }
        catch (Exception ex)
        {
            throw new EngineLaunchException(ex.Message, ex);
        }
    }

    public void OpenDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            throw new EngineLaunchException(Loc.L("err.folder_missing", directory));
        Process.Start(new ProcessStartInfo("xdg-open", $"\"{directory}\"") { UseShellExecute = false });
    }
}
