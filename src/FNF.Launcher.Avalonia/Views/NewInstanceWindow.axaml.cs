using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using FNF.Launcher.Avalonia.Dialogs;
using FNF.Launcher.Models;

namespace FNF.Launcher.Avalonia.Views;

public sealed record EngineListItem(string DisplayName, string Note, EngineDefinition Engine);

public partial class NewInstanceWindow : Window
{
    public (string Name, EngineDefinition Engine)? Result { get; private set; }

    public NewInstanceWindow(IReadOnlyList<EngineDefinition> engines)
    {
        InitializeComponent();
        var items = engines.Select(e => new EngineListItem(e.DisplayName, BuildNote(e), e)).ToList();
        EngineList.ItemsSource = items;
        CreateButton.Click += OnCreate;
        CancelButton.Click += (_, _) => Close();
    }

    private static string BuildNote(EngineDefinition engine) => engine switch
    {
        { IsCustom: true } => "Engine custom",
        { IsLinuxSupported: false } => "⚠ " + (engine.Notes ?? "Sin build Linux"),
        { Notes: not null, RepoOwner: not null } => engine.Notes,
        { RepoOwner: not null } => $"github.com/{engine.RepoOwner}/{engine.RepoName}",
        _ => ""
    };

    private void OnCreate(object? sender, RoutedEventArgs e)
    {
        var name = NameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            _ = Dialog.Alert(this, "Falta el nombre", "Necesitás un nombre para la instancia.");
            return;
        }
        if (EngineList.SelectedItem is not EngineListItem selected)
        {
            _ = Dialog.Alert(this, "Elegí un engine", "Necesitás elegir el engine de la lista.");
            return;
        }
        Result = (name, selected.Engine);
        Close();
    }
}
