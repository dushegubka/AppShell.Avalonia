namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal abstract class NavigationLab
{
    protected readonly AppShell Shell = new() { HandleSystemBack = false, Background = Brushes.White };
    protected readonly TextBlock Status = Note("");
    protected INavigator Nav => Shell.ShellNavigation;

    protected NavigationLab()
    {
        Shell.NavigationFailed += (_, error) => Status.Text = error.Message;
    }

    internal Control Build()
    {
        Shell.SelectedIndex = 0;
        var grid = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Background = Brushes.White };
        grid.Children.Add(Shell);
        var footer = new Border
        {
            Background = Brush.Parse("#EEF1FF"),
            Padding = new Thickness(14, 10),
            Child = Status
        };
        Grid.SetRow(footer, 1);
        grid.Children.Add(footer);
        return grid;
    }

    protected void AddSection(string id, string label, ContentPage page) =>
        Shell.Items.Add(new ShellSection { Id = id, Header = label, Content = page });

    protected static ContentPage Page(string title, params Control[] children)
    {
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        foreach (var child in children)
            panel.Children.Add(child);
        return new ContentPage { Header = title, Content = new ScrollViewer { Content = panel } };
    }

    protected static TextBlock Note(string message) => new()
    {
        Text = message,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#424B67")
    };

    protected Button ActionButton(string label, Func<Task> action, bool primary = false)
    {
        var button = new Button { Content = label };
        if (primary)
            button.Classes.Add("primary");
        button.Click += async (_, _) =>
        {
            try
            {
                await action();
            }
            catch (Exception error)
            {
                Status.Text = error.Message;
            }
        };
        return button;
    }

    protected Button Back() => ActionButton(Pick("Назад", "Back"), () => Nav.GoBackAsync());
    protected Task Open(ContentPage page) => Nav.PushAsync(new ShellPageRequest(page));
}
