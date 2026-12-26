namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia;

internal static class ModalUi
{
    internal static TextBlock Label(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        FontSize = 14,
        Foreground = Brush.Parse("#43516B")
    };

    internal static Control Panel(string title, params Control[] children)
    {
        var heading = Label(title);
        heading.FontSize = 19;
        heading.FontWeight = FontWeight.SemiBold;
        heading.Foreground = Brush.Parse("#222958");
        var stack = new StackPanel { Spacing = 10, Children = { heading } };
        foreach (var child in children)
        {
            stack.Children.Add(child);
        }

        return new ScrollViewer
        {
            MaxWidth = 390,
            MaxHeight = 378,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Content = new Border
            {
                Padding = new Thickness(18),
                Background = Brushes.White,
                CornerRadius = new CornerRadius(14),
                Child = stack
            }
        };
    }

    internal static Button ActionButton(string caption, Action action, bool primary = false)
    {
        var button = MakeButton(caption, primary);
        button.Click += (_, _) => action();
        return button;
    }

    internal static Button MakeButton(string caption, bool primary)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = caption, TextWrapping = TextWrapping.Wrap },
            HorizontalContentAlignment = HorizontalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Stretch
        };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        return button;
    }

    internal static Button Run(string caption, Func<Task> action, bool primary = true)
    {
        var button = MakeButton(caption, primary);
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await action();
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }
}
