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
using global::Avalonia.Controls.Primitives;
using static CatalogRows;

internal sealed class OverviewPage : ScrollViewer
{
    private readonly UniformGrid _tiles = new() { Columns = 2 };
    private readonly StackPanel _content = new() { Spacing = 16, MaxWidth = 1100 };
    private readonly StackPanel _recent = new() { Spacing = 4 };
    private readonly Handbook _book;
    private readonly Action<Recipe> _open;
    private readonly TextBlock _shortcut;
    private readonly TextBlock _title;

    internal OverviewPage(Handbook book, Action<ArtworkKind> navigate, Action<Recipe> open, Action search)
    {
        _book = book;
        _open = open;
        _title = Label(Pick("Обзор", "Overview"), 36, true);
        _content.Children.Add(_title);
        var input = ActionButton(Pick("Поиск", "Search"), search);
        input.Classes.Clear();
        input.Classes.Add("tile");
        input.Margin = new Thickness(6, 0);
        _shortcut = Label("Ctrl K", 13);
        var prompt = Label(Pick("Найти пример, рецепт или API", "Find an example, recipe or API"), 16);
        var searchIcon = new global::Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse("M2 9 A7 7 0 1 0 16 9 A7 7 0 1 0 2 9 M14 14 L20 20"),
            Width = 24, Height = 22, VerticalAlignment = VerticalAlignment.Center,
            Stroke = Muted, StrokeThickness = 1.8
        };
        Grid.SetColumn(prompt, 1);
        Grid.SetColumn(_shortcut, 2);
        input.Content = new Grid
        {
            Margin = new Thickness(15, 13), ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            ColumnSpacing = 10, Children = { searchIcon, prompt, _shortcut }
        };
        _content.Children.Add(input);
        _content.Children.Add(_tiles);
        Content = _content;
        foreach (var kind in Enum.GetValues<ArtworkKind>())
        {
            _tiles.Children.Add(new OverviewTile(kind, navigate));
        }

        _content.Children.Add(_recent);
        SizeChanged += (_, e) => Resize(e.NewSize.Width);
        Refresh();
    }

    internal void Refresh()
    {
        _recent.Children.Clear();
        var empty = _book.Recent.Count == 0;
        var heading = Label(empty ? Pick("С чего начать", "Getting started") : Pick("Недавние", "Recent"), 21, true);
        heading.Margin = new Thickness(8, 0, 0, 6);
        _recent.Children.Add(heading);
        var items = empty ? _book.Gallery.Take(3) : _book.Recent;
        foreach (var item in items)
        {
            _recent.Children.Add(Row(_book, item, _open));
        }
    }

    private void Resize(double width)
    {
        _content.Margin = new Thickness(width < 600 ? 10 : 30, width < 600 ? 12 : 26);
        _content.Spacing = width < 600 ? 8 : 16;
        _tiles.Columns = width >= 800 ? 2 : 1;
        _shortcut.IsVisible = width >= 600;
        _title.IsVisible = width >= 600;
        _title.Margin = new Thickness(6, 0);
    }
}
