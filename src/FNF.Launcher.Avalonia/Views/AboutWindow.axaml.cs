using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        Title = Loc.L("about.title");
        var version = typeof(AboutWindow).Assembly.GetName().Version?.ToString(3) ?? "0.1.1";
        AboutText.Text = Loc.L("about.text", version);
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Close();
}
