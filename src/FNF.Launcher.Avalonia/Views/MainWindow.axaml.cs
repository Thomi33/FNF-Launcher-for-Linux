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
                _ = Dialog.Alert(this, "Engines custom con problemas", string.Join("\n", catalog.Warnings));
        };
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
            _ = Dialog.Alert(this, "Error cargando instancias", ex.Message);
        }
        finally
        {
            SelectedNameText.Text = "…";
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
        SelectedNameText.Text = item?.Name ?? "…";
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
            _ = Dialog.Alert(this, "Engine no disponible en Linux",
                $"{result.Engine.DisplayName}: {result.Engine.Notes ?? "Este engine no publica builds Linux."}");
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
            _ = Dialog.Alert(this, "Instalación cancelada", "Se canceló la instalación; no se creó la instancia.");
        else if (error is not null)
            _ = Dialog.Alert(this, "No se pudo instalar el engine", error.Message);

        LoadInstances();
    }

    private async void OnAddExisting(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Elegí la carpeta de una instalación existente del engine",
            AllowMultiple = false
        });
        if (folders.Count == 0) return;
        var source = folders[0].TryGetLocalPath();
        if (source is null)
        {
            _ = Dialog.Alert(this, "Importar existente", "No se pudo obtener la ruta de la carpeta elegida.");
            return;
        }

        var suggested = Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar));
        var name = await Dialog.InputBox(this, "Importar existente", "Nombre de la instancia:", suggested);
        if (name is null) return;

        try
        {
            _instances.AddExisting(source, name);
            LoadInstances();
        }
        catch (Exception ex)
        {
            _ = Dialog.Alert(this, "No se pudo importar", ex.Message);
        }
    }

    private void RunSelected()
    {
        if (Selected is not { } item) return;
        try { _launcher.Start(item.Instance); }
        catch (Exception ex) { _ = Dialog.Alert(this, "No se pudo ejecutar", ex.Message); }
    }

    private void ShowSelectedFolder()
    {
        if (Selected is not { } item) return;
        try { _launcher.OpenDirectory(item.Instance.Directory); }
        catch (Exception ex) { _ = Dialog.Alert(this, "No se pudo abrir la carpeta", ex.Message); }
    }

    private async void OnInstallMod(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Elegí el mod a instalar",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Mods y archivos comprimidos") { Patterns = ["*.fnf", "*.zip", "*.7z", "*.rar"] },
                new FilePickerFileType("Todos los archivos") { Patterns = ["*"] }
            ]
        });
        if (files.Count == 0) return;
        var path = files[0].TryGetLocalPath();
        if (path is null) return;

        try
        {
            _instances.InstallMod(item.Instance, path);
            _ = Dialog.Alert(this, "Mod instalado", "El mod se extrajo en la carpeta mods del engine.");
        }
        catch (Exception ex)
        {
            _ = Dialog.Alert(this, "No se pudo instalar el mod", ex.Message);
        }
    }

    private async void OnDuplicate(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var name = await Dialog.InputBox(this, "Duplicar instancia",
            $"Nombre para la copia de '{item.Name}':", $"{item.Name} copy");
        if (name is null) return;
        try { _instances.Duplicate(item.Name, name); LoadInstances(); }
        catch (Exception ex) { _ = Dialog.Alert(this, "No se pudo duplicar", ex.Message); }
    }

    private async void OnRename(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var name = await Dialog.InputBox(this, "Renombrar instancia", "Nuevo nombre:", item.Name);
        if (name is null || name == item.Name) return;
        try { _instances.Rename(item.Name, name); LoadInstances(); }
        catch (Exception ex) { _ = Dialog.Alert(this, "No se pudo renombrar", ex.Message); }
    }

    private async void OnDelete(object? sender, RoutedEventArgs e)
    {
        if (Selected is not { } item) return;
        var confirmed = await Dialog.Confirm(this, "Eliminar instancia",
            $"¿Eliminar '{item.Name}' y todos sus archivos?\nSe moverá a la papelera si está disponible.");
        if (!confirmed) return;
        try { _instances.Delete(item.Name); LoadInstances(); }
        catch (Exception ex) { _ = Dialog.Alert(this, "No se pudo eliminar", ex.Message); }
    }

    private async void OnSettings(object? sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_paths, _settings, (App)Application.Current!);
        await window.ShowDialog(this);
        LoadInstances();
    }
}

