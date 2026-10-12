using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using FNF.Launcher.Avalonia.Dialogs;
using FNF.Launcher.Models;
using FNF.Launcher.Services;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia.Views;

public sealed record InstanceListItem(IImage? Icon, string Name, GameInstance Instance);

public partial class MainWindow : Window
{
    private readonly XdgPathProvider _paths;
    private readonly SettingsService _settings;
    private readonly GitHubReleaseService _releases = new();
    private readonly DownloadService _downloads = new();
    private readonly InstanceService _instances;
    private readonly EngineLauncher _launcher = new();
    private readonly ObservableCollection<InstanceListItem> _items = [];

    public MainWindow(XdgPathProvider paths, SettingsService settings)
    {
        InitializeComponent();
        _paths = paths;
        _settings = settings;
        _instances = new InstanceService(paths, settings, _releases, _downloads, new ExtractionService(), new ExecutableResolver());

        try
        {
            using var iconStream = AssetLoader.Open(new Uri("avares://FNF.Launcher.Avalonia/Assets/app-icon.png"));
            Icon = new WindowIcon(iconStream);
        }
        catch
        {
            // El ícono placeholder es opcional.
        }

        NewInstanceButton.Click += OnNewInstance;
        AddExistingButton.Click += OnAddExisting;
        RefreshButton.Click += (_, _) => LoadInstances();
        SettingsButton.Click += OnSettings;
        AboutButton.Click += (_, _) => _ = new AboutWindow().ShowDialog(this);
        InstancesList.SelectionChanged += OnSelectionChanged;
        InstancesList.DoubleTapped += (_, _) => RunSelected();
        RunButton.Click += (_, _) => RunSelected();
        ShowFolderButton.Click += (_, _) => ShowSelectedFolder();
        InstallModButton.Click += OnInstallMod;
        DuplicateButton.Click += OnDuplicate;
        RenameButton.Click += OnRename;
        DeleteButton.Click += OnDelete;

        Loaded += (_, _) =>
        {
            LoadInstances();
            var catalog = new EngineCatalogService(_paths.CustomEnginesDirectory);
            _ = catalog.GetEngines(); // fuerza el escaneo para poblar Warnings
            if (catalog.Warnings.Count > 0)
                _ = Dialog.Alert(this, Loc.L("catalog.warn_title"), string.Join("\n", catalog.Warnings));
        };

        ApplyTexts();
    }

    /// <summary>Aplica los textos localizados a los controles estáticos de la ventana.</summary>
    private void ApplyTexts()
    {
        NewInstanceButton.Content = Loc.L("main.new_instance");
        AddExistingButton.Content = Loc.L("main.import_existing");
        RefreshButton.Content = "↻";
        SettingsButton.Content = Loc.L("main.settings");
        AboutButton.Content = Loc.L("main.about");
        SelectedNameText.Text = Loc.L("main.selected_none");
        RunButton.Content = Loc.L("main.run");
        ShowFolderButton.Content = Loc.L("main.show_folder");
        InstallModButton.Content = Loc.L("main.install_mod");
        DuplicateButton.Content = Loc.L("main.duplicate");
        RenameButton.Content = Loc.L("main.rename");
        DeleteButton.Content = Loc.L("main.delete");
    }

    protected override void OnClosed(EventArgs e)
    {
        _downloads.Dispose();
        _releases.Dispose();
        base.OnClosed(e);
    }

    private InstanceListItem? Selected => InstancesList.SelectedItem as InstanceListItem;

    private void LoadInstances()
    {
        try
        {
            var list = _instances.ListInstances();
            _items.Clear();
            foreach (var instance in list)
                _items.Add(new InstanceListItem(LoadIcon(instance.IconPath), instance.Name, instance));
            InstancesList.ItemsSource = _items;
        }
        catch (Exception ex)
        {
            _ = Dialog.Alert(this, Loc.L("err.load_instances"), ex.Message);
        }
        finally
        {
            SelectedNameText.Text = Loc.L("main.selected_none");
            SetActionButtonsEnabled(false);
        }
    }

    private static IImage? LoadIcon(string? path)
    {
        if (path is null) return null;
        try { return new Bitmap(path); }
        catch { return null; }
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        var item = Selected;
        SelectedNameText.Text = item?.Name ?? Loc.L("main.selected_none");
        SetActionButtonsEnabled(item is not null);
    }

    private void SetActionButtonsEnabled(bool enabled)
    {
        RunButton.IsEnabled = enabled;
        ShowFolderButton.IsEnabled = enabled;
        InstallModButton.IsEnabled = enabled;
        DuplicateButton.IsEnabled = enabled;
        RenameButton.IsEnabled = enabled;
        DeleteButton.IsEnabled = enabled;
    }

    private async void OnNewInstance(object? sender, RoutedEventArgs e)
    {
        var catalog = new EngineCatalogService(_paths.CustomEnginesDirectory);
        var dialog = new NewInstanceWindow(catalog.GetEngines());
        await dialog.ShowDialog(this);
        if (dialog.Result is not { } result) return;

        if (!result.Engine.IsLinuxSupported)
        {
            var note = result.Engine.NoteKey is { } noteKey ? Loc.L(noteKey) : Loc.L("err.unsupported_engine_generic");
            _ = Dialog.Alert(this, Loc.L("err.unsupported_engine_title"),
                $"{result.Engine.DisplayName}: {note}");
            return;
        }
        await RunInstallAsync(result.Name, result.Engine);
    }

    private async Task RunInstallAsync(string name, EngineDefinition engine)
    {
        var progress = new DownloadWindow(engine.DisplayName);
        var cts = new CancellationTokenSource();
        progress.CancelRequested += (_, _) => cts.Cancel();
        progress.Closing += (_, _) => cts.Cancel();
        var showing = progress.ShowDialog(this);
        var reporter = new Progress<InstallProgress>(progress.UpdateProgress);

        Exception? error = null;
        try
        {
            await _instances.InstallEngineInstanceAsync(name, engine, reporter, cts.Token);
        }
        catch (Exception ex)
        {
            error = ex;
        }

        progress.Close();
        await showing;

        if (error is OperationCanceledException)
            _ = Dialog.Alert(this, Loc.L("install.canceled_title"), Loc.L("install.canceled_msg"));
        else if (error is not null)
            _ = Dialog.Alert(this, Loc.L("err.install_failed_title"), error.Message);

        LoadInstances();
    }

    private async void OnAddExisting(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = Loc.L("import.pick_folder"),
            AllowMultiple = false
        });
        if (folders.Count == 0) return;
        var source = folders[0].TryGetLocalPath();
        if (source is null)
        {
            _ = Dialog.Alert(this, Loc.L("import.title"), Loc.L("import.no_path"));
            return;
        }

        var suggested = Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar));
        var name = await Dialog.InputBox(this, Loc.L("import.title"), Loc.L("import.name_label"), suggested);
        if (name is null) return;

        try
        {
            _instances.AddExisting(source, name);
            LoadInstances();
        }
        catch (Exception ex)
        {
            _ = Dialog.Alert(this, Loc.L("err.import_failed_title"), ex.Message);
        }
    }

    private void RunSelected()
    {
        if (Selected is not { } item) return;
        try { _launcher.Start(item.Instance); }
        catch (Exception ex) { _ = Dialog.Alert(this, Loc.L("err.run_failed_title"), ex.Message); }
    }

    private void ShowSelectedFolder()
    {
        if (Selected is not { } item) return;
        try { _launcher.OpenDirectory(item.Instance.Directory); }
        catch (Exception ex) { _ = Dialog.Alert(this, Loc.L("err.open_folder_failed_title"), ex.Message); }
    }

    private async void OnInstallMod(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Loc.L("mod.pick"),
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(Loc.L("mod.filter_name")) { Patterns = ["*.fnf", "*.zip", "*.7z", "*.rar"] },
                new FilePickerFileType(Loc.L("mod.all_files")) { Patterns = ["*"] }
            ]
        });
        if (files.Count == 0) return;
        var path = files[0].TryGetLocalPath();
        if (path is null) return;

        try
        {
            _instances.InstallMod(item.Instance, path);
            _ = Dialog.Alert(this, Loc.L("mod.installed_title"), Loc.L("mod.installed_msg"));
        }
        catch (Exception ex)
        {
            _ = Dialog.Alert(this, Loc.L("err.mod_failed_title"), ex.Message);
        }
    }

    private async void OnDuplicate(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var name = await Dialog.InputBox(this, Loc.L("dup.title"),
            Loc.L("dup.label", item.Name), $"{item.Name} {Loc.L("instance.copy")}");
        if (name is null) return;
        try { _instances.Duplicate(item.Name, name); LoadInstances(); }
        catch (Exception ex) { _ = Dialog.Alert(this, Loc.L("err.duplicate_failed_title"), ex.Message); }
    }

    private async void OnRename(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var name = await Dialog.InputBox(this, Loc.L("rename.title"), Loc.L("rename.label"), item.Name);
        if (name is null || name == item.Name) return;
        try { _instances.Rename(item.Name, name); LoadInstances(); }
        catch (Exception ex) { _ = Dialog.Alert(this, Loc.L("err.rename_failed_title"), ex.Message); }
    }

    private async void OnDelete(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var confirmed = await Dialog.Confirm(this, Loc.L("del.title"),
            Loc.L("del.msg", item.Name));
        if (!confirmed) return;
        try { _instances.Delete(item.Name); LoadInstances(); }
        catch (Exception ex) { _ = Dialog.Alert(this, Loc.L("err.delete_failed_title"), ex.Message); }
    }

    private async void OnSettings(object? sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_paths, _settings, (App)Application.Current!);
        await window.ShowDialog(this);
        ApplyTexts(); // pudo cambiar el idioma
        LoadInstances();
    }
}

