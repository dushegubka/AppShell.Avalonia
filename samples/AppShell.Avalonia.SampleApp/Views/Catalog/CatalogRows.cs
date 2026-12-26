namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Controls.Catalog;
using global::AppShell.Avalonia.SampleApp.Examples;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Automation;

internal static class CatalogRows
{
    internal static readonly IBrush Ink = Brush.Parse("#161828");
    internal static readonly IBrush Muted = Brush.Parse("#565D74");
    internal static readonly IBrush Accent = Brush.Parse("#5037EB");
    internal static readonly IBrush Line = Brush.Parse("#DEE1ED");

    internal static TextBlock Label(string text, double size = 15, bool strong = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = strong ? Ink : Muted,
        FontWeight = strong ? FontWeight.SemiBold : FontWeight.Normal,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };

    internal static Button ActionButton(string name, Action action)
    {
        var button = new Button { Content = name, Classes = { "flat" } };
        button.Click += (_, _) => action();
        return button;
    }

    internal static Button Star(Handbook book, Recipe item, Action? updated)
    {
        var star = new Button { Classes = { "flat" }, FontSize = 23, VerticalAlignment = VerticalAlignment.Center };

        void Refresh(bool saved)
        {
            star.Content = new global::Avalonia.Controls.Shapes.Path
            {
                Width = 22,
                Height = 22,
                Data = Geometry.Parse("M11 1 L14 8 21 9 16 14 17 21 11 17 5 21 6 14 1 9 8 8 Z"),
                Stroke = saved ? Accent : Muted,
                StrokeThickness = 1.5,
                StrokeJoin = PenLineJoin.Round,
                Fill = saved ? Accent : null
            };
            star.Foreground = saved ? Accent : Muted;
            var hint = saved
                ? Pick("Убрать из избранного", "Remove from favorites")
                : Pick("В избранное", "Add to favorites");
            AutomationProperties.SetName(star, hint + " · " + item.Title);
            ToolTip.SetTip(star, hint);
        }

        Refresh(book.IsSaved(item.Id));
        star.Click += (_, _) =>
        {
            Refresh(book.Toggle(item.Id));
            updated?.Invoke();
        };
        return star;
    }

    internal static Control Row(Handbook book, Recipe item, Action<Recipe> open, Action? updated = null,
        bool selected = false, bool compact = false)
    {
        var name = Label(item.Title, compact ? 14 : 16, true);
        var button = ActionButton(item.Title, () => open(item));
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.VerticalAlignment = VerticalAlignment.Stretch;
        button.Padding = new Thickness(12, 10);
        button.Content = compact
            ? name
            : new StackPanel
            {
                Spacing = 3,
                Children = { name, Label(item.DesktopOnly ? "Windows · " + item.Group : item.Group, 13) }
            };
        AutomationProperties.SetName(button, item.Title);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { button } };
        if (!compact)
        {
            var star = Star(book, item, updated);
            Grid.SetColumn(star, 1);
            grid.Children.Add(star);
        }

        return new Border
        {
            Background = selected ? Brush.Parse("#EFEDFF") : Brushes.Transparent,
            BorderThickness = new Thickness(0, 0, 0, compact || selected ? 0 : 1),
            CornerRadius = selected ? new CornerRadius(10) : default,
            BorderBrush = Line,
            Child = grid
        };
    }
}
