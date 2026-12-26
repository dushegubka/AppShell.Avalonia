namespace AppShell.Avalonia.SampleApp.Examples.Expert.FeatureModules;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;

internal static class FeatureUi
{
    internal static readonly IBrush Violet = Brush.Parse("#5037EB");
    internal static readonly IBrush Line = Brush.Parse("#DFE1EB");
    internal static readonly IBrush Tint = Brush.Parse("#EFEDFF");

    internal static TextBlock Text(string text, bool heading = false)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = heading ? 20 : 15,
            FontWeight = heading ? FontWeight.Bold : FontWeight.Normal,
            Foreground = Brush.Parse(heading ? "#16162D" : "#4E566F"),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    internal static Button ActionButton(string text, Action run, bool primary = false)
    {
        var button = new Button
        {
            Content = text,
            MinHeight = 42,
            Padding = new Thickness(14, 8),
            CornerRadius = new CornerRadius(8),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary)
            button.Classes.Add("primary");
        button.Click += (_, _) => run();
        return button;
    }

    internal static ContentPage Page(params Control[] controls)
    {
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 14 };
        foreach (var child in controls)
            panel.Children.Add(child);
        var page = new ContentPage
        {
            Background = Brushes.White,
            Content = new ScrollViewer { Content = panel }
        };
        NavigationPage.SetHasNavigationBar(page, false);
        global::AppShell.Avalonia.Controls.AppShell.SetIsNavigationVisible(page, false);
        return page;
    }
}
