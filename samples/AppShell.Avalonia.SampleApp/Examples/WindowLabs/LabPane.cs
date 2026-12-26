namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class LabPane
{
    internal LabPane(AppShellSession session, string title)
    {
        Session = session;
        RootPage = Page(Body);
        var section = new ShellSection { Id = "workspace", Header = title, Content = RootPage, PageTransition = null };
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(section, false);
        var shell = new AppShell
        {
            Session = session, HandleSystemBack = false, IsAdaptive = false, PageTransition = null, Items = { section },
            SelectedIndex = 0
        };
        var workspace = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
        Grid.SetRow(Actions, 1);
        workspace.Children.Add(shell);
        workspace.Children.Add(Actions);
        View = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new AppShellOverlayHost { Session = session, Content = workspace }
        };
        Body.Children.Add(new TextBlock
        {
            Text = title,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush.Parse("#3730A3"),
            FontSize = 19,
            FontWeight = FontWeight.SemiBold
        });
    }

    internal AppShellSession Session { get; }
    internal ContentPage RootPage { get; }
    internal Border View { get; }
    internal StackPanel Actions { get; } = new() { Margin = new Thickness(16, 0, 16, 12) };
    internal StackPanel Body { get; } = new() { Spacing = 10, Margin = new Thickness(16) };

    internal static ContentPage Page(Control body)
    {
        var page = new ContentPage { Content = new ScrollViewer { Content = body } };
        NavigationPage.SetHasNavigationBar(page, false);
        AppShell.SetIsNavigationVisible(page, false);
        return page;
    }

    internal static TextBlock Guide(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        FontWeight = FontWeight.SemiBold,
        Foreground = Brush.Parse("#3730A3")
    };

    internal static TextBlock Label(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#475569")
    };

    internal static Button ActionButton(string caption, Action action, bool primary = false)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = caption, TextWrapping = TextWrapping.Wrap },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        button.Click += (_, _) => action();
        return button;
    }
}
