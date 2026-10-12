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

        InstancesPathText.Text = "Actual: " +
            (settings.Current.CustomInstancesDirectory is { Length: > 0 } custom
                ? custom
                : paths.InstancesDirectory);

        Wire(SystemTheme, "system");
        Wire(DarkTheme, "dark");
        Wire(LightTheme, "light");

        OpenConfigButton.Click += (_, _) =>
        {
            try { new EngineLauncher().OpenDirectory(_paths.ConfigDirectory); }
            catch (Exception ex) { _ = Dialogs.Dialog.Alert(this, "Ajustes", ex.Message); }
        };
        DoneButton.Click += (_, _) => Close();
    }

    private void Wire(RadioButton radioButton, string theme)
        => radioButton.IsCheckedChanged += (_, _) =>
        {
            if (radioButton.IsChecked == true) Apply(theme);
        };

    private void Apply(string theme)
    {
        _settings.SetTheme(theme);
        _app.ApplyTheme(theme);
    }
}
