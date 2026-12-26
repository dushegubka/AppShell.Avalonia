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

internal sealed class LibraryPage : Grid, IAsyncDisposable
{
    private readonly Handbook _book;
    private readonly bool _gallery;
    private readonly Grid _directory = new() { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*") };
    private readonly StackPanel _list = new() { Spacing = 2 };
    private readonly TextBox _search;
    private readonly ComboBox _groups = new() { HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 42 };
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _title;
    private readonly Border _divider = new() { BorderBrush = Line, BorderThickness = new Thickness(0, 0, 1, 0) };
    private ExampleView? _detail;
    private bool _wide;
    internal event Action? DetailChanged;
    internal Recipe? Current { get; private set; }

    internal LibraryPage(Handbook book, bool gallery)
    {
        _book = book;
        _gallery = gallery;
        ColumnDefinitions = new ColumnDefinitions("*,Auto");
        _title = Label(gallery ? Pick("Галерея", "Gallery") : Pick("Рецепты", "Recipes"), 25, true);
        _title.Margin = new Thickness(6, 0, 0, 14);
        _directory.Margin = new Thickness(13, 20, 13, 0);
        _directory.Children.Add(_title);
        _search = new TextBox
            { PlaceholderText = Pick("Поиск по задаче или API", "Find a task or API"), MinHeight = 44 };
        Grid.SetRow(_search, 1);
        _directory.Children.Add(_search);
        _groups.Margin = new Thickness(0, 8, 0, 8);
        _groups.Items.Add(Pick("Все категории", "All categories"));
        foreach (var group in book.Recipes.Select(item => item.Group).Distinct().Order())
        {
            _groups.Items.Add(group);
        }

        _groups.SelectedIndex = 0;
        Grid.SetRow(_groups, 2);
        _directory.Children.Add(_groups);
        _scroll = new ScrollViewer { Content = _list };
        Grid.SetRow(_scroll, 3);
        _directory.Children.Add(_scroll);
        _divider.Child = _directory;
        Children.Add(_divider);

        _search.TextChanged += (_, _) => Filter();
        _groups.SelectionChanged += (_, _) => Filter();
        SizeChanged += (_, e) =>
        {
            var wide = e.NewSize.Width >= 805;
            if (wide == _wide)
            {
                return;
            }

            _wide = wide;
            ArrangePanes();
            Refresh();
        };
        Refresh();
    }

    private void Filter()
    {
        _scroll.Offset = default;
        Refresh();
    }

    internal void Refresh()
    {
        _list.Children.Clear();
        var group = _groups.SelectedItem as string;
        var source = _gallery ? _book.Gallery : _book.Recipes;
        var matches = _book.Search(source, _search.Text ?? string.Empty)
            .Where(item => _groups.SelectedIndex <= 0 || item.Group == group).ToArray();
        if (matches.Length == 0)
        {
            var notice = Label(Pick("Совпадений нет", "No matches"));
            notice.Margin = new Thickness(10, 18);
            _list.Children.Add(notice);
            return;
        }

        foreach (var section in matches.GroupBy(item => item.Group))
        {
            var heading = Label(section.Key, 13, true);
            heading.Margin = new Thickness(12, 18, 0, 5);
            heading.Foreground = Muted;
            _list.Children.Add(heading);
            foreach (var item in section)
            {
                _list.Children.Add(Row(_book, item, entry => Open(entry), Refresh, item == Current,
                    _wide));
            }
        }

        if (_wide && _detail is null)
        {
            Open(matches[0], false);
        }
    }

    internal void Open(Recipe recipe, bool remember = true, bool showCode = false)
    {
        if (Current == recipe && !showCode)
        {
            return;
        }

        ClearDetail();
        if (remember)
        {
            _book.Remember(recipe);
        }

        Current = recipe;
        _detail = new ExampleView(_book, recipe, _gallery, showCode);
        _detail.BackRequested += OnBack;
        SetColumn(_detail, 1);
        Children.Add(_detail);
        DetailChanged?.Invoke();
        ArrangePanes();
        if (_wide)
        {
            Refresh();
        }
    }

    private void ArrangePanes()
    {
        var split = _wide && _detail is not null;
        _divider.IsVisible = _wide || _detail is null;
        ColumnDefinitions[0].Width = split ? new GridLength(278)
            : _detail is null ? GridLength.Star : new GridLength(0);
        ColumnDefinitions[1].Width = _detail is null ? new GridLength(0) : GridLength.Star;
        _divider.BorderThickness = split ? new Thickness(0, 0, 1, 0) : default;
    }

    internal bool Back()
    {
        if (_detail is null)
        {
            return false;
        }

        ClearDetail();
        ArrangePanes();
        return true;
    }

    private void OnBack(object? sender, EventArgs args) => Back();

    private void ClearDetail()
    {
        if (_detail is not { } old)
        {
            return;
        }

        _detail = null;
        Current = null;
        old.BackRequested -= OnBack;
        Children.Remove(old);
        _ = old.DisposeAsync();
    }

    public ValueTask DisposeAsync()
    {
        var old = _detail;
        _detail = null;
        return old?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}
