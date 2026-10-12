using System;
using Avalonia.Controls;
using FNF.Launcher.Models;

namespace FNF.Launcher.Avalonia.Views;

public partial class DownloadWindow : Window
{
    public event EventHandler? CancelRequested;

    public DownloadWindow(string engineName)
    {
        InitializeComponent();
        TitleText.Text = $"Instalando {engineName}";
        ProgressBar.Value = 0;
        StatusText.Text = "Preparando…";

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
            StatusText.Text = "¡Listo!";
            return;
        }

        var phase = progress.Phase switch
        {
            InstallPhase.ResolvingAsset => "Consultando release",
            InstallPhase.Downloading => "Descargando",
            InstallPhase.Extracting => "Extrayendo",
            InstallPhase.ResolvingExecutable => "Localizando ejecutable",
            _ => "Trabajando"
        };
        StatusText.Text = $"{phase} — {progress.Message}";
        ProgressBar.Value = progress.Fraction is { } fraction ? Math.Clamp(fraction, 0f, 1f) * 100 : 0;
    }
}
