namespace AppShell.Avalonia.SampleApp.Examples.PanelLabs;

using static Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using Overlays.Results;

internal static class PanelUi
{
    internal static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = Brush.Parse("#424D66"),
        VerticalAlignment = VerticalAlignment.Center,
        TextWrapping = TextWrapping.Wrap
    };

    internal static TextBlock Heading(string text) => new()
    {
        Text = text,
        FontSize = 21,
        Foreground = Brush.Parse("#171B30"),
        FontWeight = FontWeight.Bold,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };

    internal static Border Preview(Control child) => new()
    {
        Background = Brush.Parse("#F3F4FF"),
        BorderBrush = Brush.Parse("#E2E5FA"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(14),
        Child = child
    };

    internal static Button ActionButton(string caption, Action invoke, bool primary = false)
    {
        var button = CreateButton(caption, primary);
        button.Click += (_, _) => invoke();
        return button;
    }

    internal static Button ActionButton(string caption, Func<Task> invoke, bool primary = false)
    {
        var button = CreateButton(caption, primary);
        button.Click += async (_, _) => await invoke();
        return button;
    }

    private static Button CreateButton(string caption, bool primary)
    {
        var button = new Button
        {
            Content = caption,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        return button;
    }

    internal static Grid Pair(Control left, Control right, string columns = "*,Auto")
    {
        Grid.SetColumn(right, 1);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(columns),
            ColumnSpacing = 10,
            Children = { left, right }
        };
    }

    internal static Control Editor(OverlayContext<string, string> context, string title,
        string note, Control? extra = null)
    {
        var input = new TextBox { Text = context.Input };
        var save = ActionButton(Pick("Сохранить", "Save"), () => context.Complete(input.Text?.Trim() ?? ""), true);
        input.TextChanged += (_, _) => save.IsEnabled = !string.IsNullOrWhiteSpace(input.Text);
        input.Loaded += (_, _) => input.Focus();
        var form = new StackPanel
        {
            Spacing = 10,
            MinWidth = 180,
            MaxWidth = 320,
            Children = { Heading(title), input, Label(note) }
        };
        if (extra is not null)
        {
            form.Children.Add(extra);
        }

        form.Children.Add(Pair(ActionButton(Pick("Отмена", "Cancel"), context.Cancel), save, "*,*"));
        return form;
    }
}
