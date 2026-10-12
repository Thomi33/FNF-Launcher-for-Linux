using System;
using Avalonia.Controls;
using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia.Views;

public partial class DownloadWindow : Window
{
    public event EventHandler? CancelRequested;

    public DownloadWindow(string engineName)
    {
        InitializeComponent();
        Title = Loc.L("download.title");
        TitleText.Text = Loc.L("download.installing", engineName);
        ProgressBar.Value = 0;
        StatusText.Text = Loc.L("download.preparing");

        CancelButton.Click += (_, _) =>
        {
            CancelButton.IsEnabled = false;
            CancelRequested?.Invoke(this, EventArgs.Empty);
        };
    }

    public void UpdateProgress(InstallProgress progress)
    {
        if (progress.Phase == InstallPhase.Done)
        {
            ProgressBar.Value = 100;
            StatusText.Text = Loc.L("download.done");
            return;
        }

        var phase = progress.Phase switch
        {
            InstallPhase.ResolvingAsset => Loc.L("phase.resolving"),
            InstallPhase.Downloading => Loc.L("phase.downloading"),
            InstallPhase.Extracting => Loc.L("phase.extracting"),
            InstallPhase.ResolvingExecutable => Loc.L("phase.resolving_exe"),
            _ => Loc.L("phase.working")
        };
        StatusText.Text = $"{phase} — {progress.Message}";
        ProgressBar.Value = progress.Fraction is { } fraction ? Math.Clamp(fraction, 0f, 1f) * 100 : 0;
    }
}
