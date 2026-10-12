using System;
using Avalonia;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using FNF.Launcher.Avalonia.Views;
using FNF.Launcher.Services;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var paths = new XdgPathProvider();
        var settings = new SettingsService(paths.SettingsFile);
        Loc.SetLanguage(Loc.ResolveEffective(settings.Current.Language));
        ApplyTheme(settings.Current.Theme);
        new MainWindow(paths, settings).Show();
        base.OnFrameworkInitializationCompleted();
    }

    public void ApplyTheme(string theme)
    {
        RequestedThemeVariant = theme.Trim().ToLowerInvariant() switch
        {
            "dark" => ThemeVariant.Dark,
            "light" => ThemeVariant.Light,
            _ => ThemeVariant.Default
        };
    }
}
