namespace AppShell.Avalonia.SampleApp.Examples.Expert.UnifiedWorkspace;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class WorkspaceUi
{
    internal static TextBlock Label(string text, double size = 14, bool bold = false) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, FontSize = size,
        FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = Brush.Parse(bold ? "#1A2141" : "#505978")
    };

    internal static Button ActionButton(string caption, Action handler, bool primary = false)
    {
        var button = new Button
        {
            Content = caption, HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary)
            button.Classes.Add("primary");
        button.Click += (_, _) => handler();
        return button;
    }

    internal static StackPanel Stack(params Control[] controls)
    {
        var body = new StackPanel { Spacing = 10 };
        foreach (var control in controls)
            body.Children.Add(control);
        return body;
    }

    internal static Border Card(Control body, string shade = "#F2F4FF") => new()
    {
        CornerRadius = new CornerRadius(12), Padding = new Thickness(14),
        Background = Brush.Parse(shade), Child = body
    };

    internal static ScrollViewer Scroll(Control content) => new() { Content = content, Padding = new Thickness(16) };

    internal static ContentPage Page(Control body)
    {
        var page = new ContentPage { Content = body, Background = Brushes.White };
        NavigationPage.SetHasNavigationBar(page, false);
        AppShell.SetIsNavigationVisible(page, false);
        return page;
    }

    internal static void Section(AppShell shell, string id, string name, Control content, string lines)
    {
        var page = Page(content);
        AppShell.SetIsNavigationVisible(page, true);
        var section = new ShellSection
        {
            Id = id, Header = name, Content = page, PageTransition = null,
            Icon = new global::Avalonia.Controls.Shapes.Path
            {
                Data = Geometry.Parse(lines), Width = 19, Height = 19, Stretch = Stretch.Uniform,
                Stroke = Brush.Parse("#4B46A5"), StrokeThickness = 1.8
            }
        };
        NavigationPage.SetHasNavigationBar(section, false);
        shell.Items.Add(section);
    }

    internal static AppShellOverlayHost Surface(AppShell shell) => new()
    {
        Session = shell.Session, Content = shell, ApplySafeAreaPadding = false
    };
}
