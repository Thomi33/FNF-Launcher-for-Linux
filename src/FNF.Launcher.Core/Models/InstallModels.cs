namespace FNF.Launcher.Models;

public enum InstallPhase
{
    ResolvingAsset,
    Downloading,
    Extracting,
    ResolvingExecutable,
    Done
}

public sealed record InstallProgress(InstallPhase Phase, float? Fraction, string Message);
