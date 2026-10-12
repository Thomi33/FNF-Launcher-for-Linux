using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using FNF.Launcher.Avalonia.Dialogs;
using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia.Views;

public sealed record EngineListItem(string DisplayName, string Note, EngineDefinition Engine);

public partial class NewInstanceWindow : Window
{
    public (string Name, EngineDefinition Engine)? Result { get; private set; }

    public NewInstanceWindow(IReadOnlyList<EngineDefinition> engines)
    {
        InitializeComponent();

        Title = Loc.L("new.title");
        NameLabel.Text = Loc.L("new.name_label");
        NameBox.PlaceholderText = Loc.L("new.name_placeholder");
        CreateButton.Content = Loc.L("new.create");
        CancelButton.Content = Loc.L("common.cancel");

        var items = engines.Select(e => new EngineListItem(e.DisplayName, BuildNote(e), e)).ToList();
        EngineList.ItemsSource = items;
        CreateButton.Click += OnCreate;
        CancelButton.Click += (_, _) => Close();
    }

    private static string BuildNote(EngineDefinition engine) => engine switch
    {
        { IsCustom: true } => Loc.L("new.custom_engine"),
        { IsLinuxSupported: false } => "⚠ " + (engine.NoteKey is { } key ? Loc.L(key) : Loc.L("err.unsupported_engine_generic")),
        { NoteKey: not null } => Loc.L(engine.NoteKey!),
        { RepoOwner: not null } => Loc.L("new.github_repo", engine.RepoOwner, engine.RepoName),
        _ => ""
    };

    private void OnCreate(object? sender, RoutedEventArgs e)
    {
        var name = NameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            _ = Dialog.Alert(this, Loc.L("new.missing_name"), Loc.L("new.missing_name_msg"));
            return;
        }
        if (EngineList.SelectedItem is not EngineListItem selected)
        {
            _ = Dialog.Alert(this, Loc.L("new.pick_engine"), Loc.L("new.pick_engine_msg"));
            return;
        }
        Result = (name, selected.Engine);
        Close();
    }
}
