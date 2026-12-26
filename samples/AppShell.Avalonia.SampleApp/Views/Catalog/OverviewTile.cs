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
using static CatalogRows;

internal sealed class OverviewTile : Button
{
    protected override Type StyleKeyOverride => typeof(Button);

    internal OverviewTile(ArtworkKind kind, Action<ArtworkKind> navigate)
    {
        var (title, hint) = kind switch
        {
            ArtworkKind.Gallery => (Pick("Галерея", "Gallery"), Pick("Примеры компонентов", "Component examples")),
            ArtworkKind.Playground => (Pick("Конструктор", "Playground"),
                Pick("Настройка навигации", "Navigation layouts")),
            ArtworkKind.Recipes => (Pick("Рецепты", "Recipes"), Pick("Решения с кодом", "Solutions with code")),
            ArtworkKind.Showcase => (Pick("Витрина", "Showcase"), Pick("Демо-приложения", "Sample apps")),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        Classes.Add("tile");
        Margin = new Thickness(6);
        var art = new Artwork { Kind = kind, Width = 130, Height = 98 };
        Grid.SetColumn(art, 1);
        var name = Label(title, 24, true);
        var detail = Label(hint);
        var words = new StackPanel
            { VerticalAlignment = VerticalAlignment.Center, Spacing = 5, Children = { name, detail } };
        Content = new Grid
        {
            Margin = new Thickness(16, 5, 6, 5), ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children = { words, art }
        };
        global::Avalonia.Automation.AutomationProperties.SetName(this, title);
        SizeChanged += (_, e) =>
        {
            var width = e.NewSize.Width;
            name.FontSize = width < 350 ? 19 : width < 430 ? 23 : 27;
            detail.FontSize = width < 350 ? 13 : 15;
            art.Width = Math.Clamp(width * 0.39, 80, 194);
            art.Height = art.Width * 0.75;
            MinHeight = width >= 400 ? 186 : 108;
        };
        Click += (_, _) => navigate(kind);
    }
}
