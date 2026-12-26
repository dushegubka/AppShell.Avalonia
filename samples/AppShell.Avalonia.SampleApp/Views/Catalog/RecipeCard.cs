namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Examples;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static CatalogRows;
using global::Avalonia.Automation;

internal sealed class RecipeCard : Grid
{
    internal RecipeCard(Handbook book, Recipe item, Action<Recipe> open)
    {
        Margin = new Thickness(6);
        var title = Label(item.Title, 17, true);
        var instructions = Label(item.CanRun ? item.Hint : item.PlatformMessage, 14);
        instructions.LineHeight = 20;
        var label = item.DesktopOnly ? "Windows" : item.Group;
        var level = Label($"{LevelName(item.Level)} · {label}", 13, true);
        level.Foreground = Accent;
        level.Margin = new Thickness(0, 0, 38, 5);
        var body = new StackPanel
        {
            Spacing = 8, Margin = new Thickness(17, 14, 17, 17),
            Children = { level, title, instructions }
        };
        var start = new Button
        {
            Content = body, Classes = { "tile" },
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top
        };
        AutomationProperties.SetName(start, item.Title);
        start.Click += (_, _) => open(item);
        Children.Add(start);
        var star = Star(book, item, null);
        star.HorizontalAlignment = HorizontalAlignment.Right;
        star.VerticalAlignment = VerticalAlignment.Top;
        Children.Add(star);
    }

    private static string LevelName(int level) => level switch
    {
        1 => Pick("Основы", "Basics"),
        2 => Pick("Практика", "Practice"),
        3 => Pick("Продвинутый", "Advanced"),
        4 => "Expert",
        _ => throw new ArgumentOutOfRangeException(nameof(level))
    };
}
