using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FNF.Launcher.Avalonia.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        var version = typeof(AboutWindow).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";
        AboutText.Text = $"""
            FNF Launcher Linux — v{version}
            Port nativo a Linux de FNF Launcher.

            FNF Launcher fue creado originalmente por itsoutchy:
            github.com/itsoutchy-projects/FNF-Launcher

            Los engines pertenecen a sus respectivos autores:
            • Friday Night Funkin' — Funkin' Crew
            • Psych Engine — ShadowMario
            • Kade Engine — KadeDev
            • Codename Engine — CodenameCrew
            • Leather Engine — Leather128
            • JS Engine — JordanSantiagoYT
            • FPS Plus — ThatRozebudDude
            • Doido Engine — DoidoTeam
            • Denpa Engine — UmbratheUmbreon

            Este port es una re-implementación independiente hecha con
            C#/.NET 10 + Avalonia. Su publicación está pendiente de la
            autorización del autor original:
            github.com/itsoutchy-projects/FNF-Launcher/issues/11

            Código propio bajo licencia MIT (ver LICENSE y NOTICE.md).
            """;
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Close();
}
