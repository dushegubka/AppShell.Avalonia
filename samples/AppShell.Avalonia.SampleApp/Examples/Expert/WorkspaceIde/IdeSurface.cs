namespace AppShell.Avalonia.SampleApp.Examples.Expert.WorkspaceIde;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;

internal static class IdeSurface
{
    internal static TextBlock Label(string text, int size = 14) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = size > 15 ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = Brush.Parse(size > 15 ? "#24315F" : "#4B5771"),
        TextWrapping = TextWrapping.Wrap
    };

    internal static StackPanel Column(params Control[] controls)
    {
        var panel = new StackPanel { Spacing = 9 };
        foreach (var control in controls)
            panel.Children.Add(control);
        return panel;
    }

    internal static Button Action(string title, Func<Task> command, bool primary = false)
    {
        var button = new Button { Content = title, MinHeight = 35 };
        if (primary)
            button.Classes.Add("primary");
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await command();
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }

    internal static Control Pair(Button left, Button right)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 6 };
        foreach (var button in new[] { left, right })
        {
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(button, row.Children.Count);
            row.Children.Add(button);
        }

        return row;
    }

    internal static ContentPage Page(Control body)
    {
        var page = new ContentPage { Content = body, Background = Brushes.White };
        NavigationPage.SetHasNavigationBar(page, false);
        AppShell.SetIsNavigationVisible(page, false);
        return page;
    }
}
