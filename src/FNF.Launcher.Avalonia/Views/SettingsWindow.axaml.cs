using System;
using Avalonia.Controls;
using FNF.Launcher.Services;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings;
    private readonly App _app;
    private readonly XdgPathProvider _paths;

    public SettingsWindow(XdgPathProvider paths, SettingsService settings, App app)
    {
        InitializeComponent();
        _paths = paths;
        _settings = settings;
        _app = app;

        var theme = settings.Current.Theme.Trim().ToLowerInvariant();
        SystemTheme.IsChecked = theme is "system" or "";
        DarkTheme.IsChecked = theme == "dark";
        LightTheme.IsChecked = theme == "light";

        var language = settings.Current.Language.Trim().ToLowerInvariant();
        SystemLang.IsChecked = language is "system" or "";
        SpanishLang.IsChecked = language == "es";
        EnglishLang.IsChecked = language == "en";

        Wire(SystemTheme, "system");
        Wire(DarkTheme, "dark");
        Wire(LightTheme, "light");
        WireLang(SystemLang, "system");
        WireLang(SpanishLang, "es");
        WireLang(EnglishLang, "en");

        OpenConfigButton.Click += (_, _) =>
        {
            try { new EngineLauncher().OpenDirectory(_paths.ConfigDirectory); }
            catch (Exception ex) { _ = Dialogs.Dialog.Alert(this, Loc.L("settings.title"), ex.Message); }
        };
        DoneButton.Click += (_, _) => Close();

        ApplyTexts();
    }

    private void Wire(RadioButton radioButton, string theme)
        => radioButton.IsCheckedChanged += (_, _) =>
        {
            if (radioButton.IsChecked == true) Apply(theme);
        };

    private void WireLang(RadioButton radioButton, string language)
        => radioButton.IsCheckedChanged += (_, _) =>
        {
            if (radioButton.IsChecked != true) return;
            _settings.SetLanguage(language);
            Loc.SetLanguage(Loc.ResolveEffective(language));
            ApplyTexts();
            // La ventana principal se actualiza al cerrar Ajustes (OnSettings → ApplyTexts).
        };

    private void Apply(string theme)
    {
        _settings.SetTheme(theme);
        _app.ApplyTheme(theme);
    }

    private void ApplyTexts()
    {
        Title = Loc.L("settings.title");
        ThemeLabel.Text = Loc.L("settings.theme");
        SystemTheme.Content = Loc.L("settings.theme_system");
        DarkTheme.Content = Loc.L("settings.theme_dark");
        LightTheme.Content = Loc.L("settings.theme_light");
        LanguageLabel.Text = Loc.L("settings.language");
        SystemLang.Content = Loc.L("settings.lang_system");
        SpanishLang.Content = Loc.L("settings.lang_es");
        EnglishLang.Content = Loc.L("settings.lang_en");
        InstancesFolderLabel.Text = Loc.L("settings.instances_folder");
        InstancesPathText.Text = Loc.L("settings.current",
            _settings.Current.CustomInstancesDirectory is { Length: > 0 } custom
                ? custom
                : _paths.InstancesDirectory);
        OpenConfigButton.Content = Loc.L("settings.open_config");
        DoneButton.Content = Loc.L("settings.done");
    }
}
