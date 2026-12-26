namespace AppShell.Avalonia.SampleApp.Examples.MenuLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class MenuLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var session = new AppShellSession();
        var shell = new AppShell
        {
            Session = session,
            HandleSystemBack = false,
            Background = Brushes.White,
            ClipToBounds = true
        };
        var body = id switch
        {
            RecipeId.Search or RecipeId.Motion or RecipeId.Inspector or RecipeId.FourEdges or RecipeId.ContentShade =>
                DrawerLabs.Build(shell, id),
            _ => MenuExamples.Build(shell, id)
        };
        shell.SelectedIndex = 0;
        var frame = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = body
        };
        frame.DetachedFromVisualTree += async (_, _) => await session.DisposeAsync();
        return frame;
    }

    internal static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = size > 15 ? FontWeight.SemiBold : FontWeight.Normal,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#374266")
    };

    internal static Button ActionButton(string caption, Action action)
    {
        var button = new Button { Content = caption, Classes = { "primary" } };
        button.Click += (_, _) => action();
        return button;
    }

    internal static StackPanel Column(params Control[] controls)
    {
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        foreach (var control in controls)
            panel.Children.Add(control);
        return panel;
    }

    internal static ContentPage Page(string title, Control body)
    {
        var page = new ContentPage { Header = title, Content = new ScrollViewer { Content = body } };
        NavigationPage.SetHasNavigationBar(page, false);
        return page;
    }

    internal static ShellSection AddSection(AppShell shell, string id, string name, Control content)
    {
        var section = new ShellSection { Id = id, Header = name, Content = Page(name, content) };
        NavigationPage.SetHasNavigationBar(section, false);
        shell.Items.Add(section);
        return section;
    }

    internal static Control WidthPicker(AppShell shell, params int[] widths)
    {
        var viewport = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = shell
        };
        var measure = Label("");
        measure.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        var bar = new WrapPanel { Margin = new Thickness(8) };
        foreach (var width in widths)
        {
            var button = new Button
                { Content = width.ToString(), Margin = new Thickness(3), Padding = new Thickness(9, 6) };
            button.Click += (_, _) =>
            {
                shell.MaxWidth = double.PositiveInfinity;
                shell.Width = width;
                viewport.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            };
            bar.Children.Add(button);
        }

        var reset = new Button { Content = Pick("Авто", "Auto"), Margin = new Thickness(3) };
        reset.Click += (_, _) =>
        {
            shell.Width = double.NaN;
            shell.MaxWidth = double.PositiveInfinity;
            viewport.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        };
        bar.Children.Add(reset);
        bar.Children.Add(measure);
        shell.SizeChanged += (_, e) => measure.Text = $"  {e.NewSize.Width:0} DIP";
        DockPanel.SetDock(bar, Dock.Top);
        return new DockPanel { Children = { bar, viewport } };
    }
}
