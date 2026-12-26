namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using global::Avalonia;
using global::Avalonia.Layout;
using global::Avalonia.Media;

internal static class LabUi
{
    internal static StackPanel Panel(params Control[] controls)
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(14) };
        foreach (var control in controls)
        {
            panel.Children.Add(control);
        }

        return panel;
    }

    internal static TextBlock Label(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#485574")
    };

    internal static TextBlock Heading(string text) => new()
    {
        Text = text,
        FontWeight = FontWeight.SemiBold,
        FontSize = 19,
        Foreground = Brush.Parse("#222A53"),
        TextWrapping = TextWrapping.Wrap
    };

    internal static Button Button(string label, Action click)
    {
        var button = new Button { Content = label, HorizontalAlignment = HorizontalAlignment.Stretch };
        button.Click += (_, _) => click();
        return button;
    }

    internal static Button ActionButton(string label, Func<Task> click)
    {
        var button = new Button
        {
            Content = label,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Classes = { "primary" }
        };
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await click();
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }
}
