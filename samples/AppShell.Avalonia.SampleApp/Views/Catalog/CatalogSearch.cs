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

internal sealed class CatalogSearch : Grid
{
    private readonly Handbook _book;
    private readonly Action<Recipe> _open;
    private readonly StackPanel _results = new();

    private readonly TextBox _input = new()
    {
        PlaceholderText = Pick("Найти пример, рецепт или API", "Find an example, recipe or API"),
        FontSize = 17,
        MinHeight = 48
    };

    private readonly ScrollViewer _scroll = new();
    private readonly List<Control> _rows = [];
    private readonly List<Recipe> _matches = [];
    private int _selected;
    private readonly FilterTabs _category = new(true);

    internal CatalogSearch(Handbook book, Action<Recipe> open, Action close)
    {
        _book = book;
        _open = open;
        RowDefinitions = new RowDefinitions("Auto,Auto,*");
        Margin = new Thickness(14);
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6 };
        head.Children.Add(_input);
        var cancel = ActionButton(Pick("Закрыть", "Close"), close);
        SetColumn(cancel, 1);
        head.Children.Add(cancel);
        Children.Add(head);
        _category.Margin = new Thickness(0, 8, 0, 6);
        SetRow(_category, 1);
        Children.Add(_category);
        _scroll.Content = _results;
        SetRow(_scroll, 2);
        Children.Add(_scroll);
        _input.TextChanged += (_, _) => Refresh();
        _input.AddHandler(KeyDownEvent, Navigate, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _category.SelectionChanged += (_, _) => Refresh();
        Refresh();
    }

    internal void FocusSearch() => _input.Focus();

    private void Navigate(object? sender, KeyEventArgs args)
    {
        if (_matches.Count == 0)
        {
            return;
        }

        if (args.Key == Key.Enter)
        {
            args.Handled = true;
            _open(_matches[_selected]);
        }
        else if (args.Key is Key.Up or Key.Down)
        {
            args.Handled = true;
            ((Border)_rows[_selected]).Background = Brushes.Transparent;
            _selected = Math.Clamp(_selected + (args.Key == Key.Down ? 1 : -1), 0, _matches.Count - 1);
            ((Border)_rows[_selected]).Background = Brush.Parse("#EFEDFF");
            _rows[_selected].BringIntoView();
        }
    }

    private void Refresh()
    {
        _selected = 0;
        _results.Children.Clear();
        _rows.Clear();
        _matches.Clear();
        _scroll.Offset = default;
        var query = _input.Text?.Trim() ?? string.Empty;
        var source = _category.SelectedIndex switch
        {
            1 => _book.Gallery,
            3 => _book.Recipes.Where(item => item.Keywords.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                             item.Code.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                             item.Xaml.Contains(query, StringComparison.OrdinalIgnoreCase)),
            _ => _book.Recipes
        };

        if (query.Length == 0 && _category.SelectedIndex == 0)
        {
            source = _book.Recent.Concat(_book.Gallery).Distinct();
        }

        foreach (var item in _book.Search(source, query))
        {
            var row = Row(_book, item, _open, selected: _matches.Count == 0);
            _rows.Add(row);
            _matches.Add(item);
            _results.Children.Add(row);
        }

        if (_matches.Count == 0)
        {
            _results.Children.Add(Label(Pick("Совпадений нет", "No matches")));
        }
    }
}
