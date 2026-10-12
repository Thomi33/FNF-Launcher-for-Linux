using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FNF.Launcher.Util;

namespace FNF.Launcher.Avalonia.Dialogs;

/// <summary>
/// Diálogos mínimos construidos en código (Avalonia no trae MessageBox).
/// Alert / Confirm / InputBox.
/// </summary>
public static class Dialog
{
    public static Task Alert(Window owner, string title, string message)
    {
        var window = new DialogWindow(title, message, null, Loc.L("common.ok"), showCancel: false, null);
        return window.ShowDialog(owner);
    }

    public static async Task<bool> Confirm(Window owner, string title, string message)
    {
        var window = new DialogWindow(title, message, null, Loc.L("common.yes"), showCancel: true, Loc.L("common.no"));
        await window.ShowDialog(owner);
        return window.Result;
    }

    public static async Task<string?> InputBox(Window owner, string title, string message, string initialText)
    {
        var window = new DialogWindow(title, message, initialText, Loc.L("common.ok"), showCancel: true, Loc.L("common.cancel"));
        await window.ShowDialog(owner);
        return window.Result ? window.InputText : null;
    }

    private sealed class DialogWindow : Window
    {
        public bool Result { get; private set; }
        public string? InputText => _input?.Text;

        private readonly TextBox? _input;

        public DialogWindow(string title, string message, string? initialInput, string okText, bool showCancel, string? cancelText)
        {
            _input = initialInput is null ? null : new TextBox
            {
                Text = initialInput,
                MinWidth = 280,
                Margin = new Thickness(0, 10, 0, 10)
            };

            Title = title;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SizeToContent = SizeToContent.WidthAndHeight;
            CanResize = false;
            ShowInTaskbar = false;
            MinWidth = 360;
            MaxWidth = 560;

            var okButton = new Button { Content = okText, MinWidth = 90 };
            var cancelButton = new Button { Content = cancelText ?? "Cancelar", MinWidth = 90 };

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(okButton);
            if (showCancel) buttons.Children.Add(cancelButton);

            var panel = new StackPanel { Margin = new Thickness(16), Spacing = 4 };
            panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
            if (_input is not null) panel.Children.Add(_input);
            panel.Children.Add(buttons);
            Content = panel;

            okButton.Click += (_, _) => { Result = true; Close(); };
            cancelButton.Click += (_, _) => Close();
            Closing += (_, _) => { };
        }
    }
}
