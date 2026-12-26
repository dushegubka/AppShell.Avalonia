namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Examples;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static CatalogRows;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Automation;
using global::Avalonia.Threading;

internal sealed class RecipeShelf : Grid
{
    private static readonly RecipeId[] _topics =
    [
        RecipeId.Rail, RecipeId.Forward, RecipeId.Guard, RecipeId.Split, RecipeId.Search,
        RecipeId.Confirm, RecipeId.Filters, RecipeId.Progress, RecipeId.Route, RecipeId.Restore,
        RecipeId.Debounce, RecipeId.Double, RecipeId.View, RecipeId.Minimal, RecipeId.Brand
    ];

    private readonly Handbook _book;
    private readonly bool _gallery;
    private readonly Action<Recipe> _open;
    private readonly TextBox _search = new() { MinHeight = 44 };
    private readonly FilterTabs _levels;
    private readonly StackPanel _shelf = new() { Spacing = 6 };
    private readonly ScrollViewer _scroll = new();

    private readonly Grid _tools = new()
        { RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 10, RowSpacing = 6 };

    private readonly Button _topicsButton;
    private readonly TextBlock _title;
    private readonly TextBlock _count = Label(string.Empty, 16);
    private string? _topic;
    private readonly ItemsControl _results;
    private Recipe[] _matches = [];
    private int _columns = 1;
    private Vector _topicsOffset;

    internal RecipeShelf(Handbook book, bool gallery, Action<Recipe> open)
    {
        _book = book;
        _gallery = gallery;
        _open = open;
        _results = new ItemsControl
        {
            ItemsPanel = new FuncTemplate<Panel?>(static () => new VirtualizingStackPanel()),
            ItemTemplate = new FuncDataTemplate<Recipe[]>((row, _) => CreateRow(row))
        };
        var all = Pick("Все", "All");
        var basic = Pick("Основы", "Basics");
        var practice = Pick("Практика", "Practice");
        var advanced = Pick("Сложные", "Advanced");
        _levels = new FilterTabs(all, basic, practice, advanced, "Expert");
        RowDefinitions = new RowDefinitions("Auto,Auto,*");
        var heading = new Grid
            { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(6, 0, 6, 12) };
        _topicsButton = ActionButton(Pick("‹ Темы", "‹ Topics"), () => Back());
        _topicsButton.Margin = new Thickness(0, 0, 10, 0);
        _title = Label(string.Empty, 26, true);
        SetColumn(_title, 1);
        SetColumn(_count, 2);
        heading.Children.Add(_topicsButton);
        heading.Children.Add(_title);
        heading.Children.Add(_count);
        Children.Add(heading);
        _search.PlaceholderText = Pick("Поиск по задаче или API", "Find a task or API");
        AutomationProperties.SetName(_search, _search.PlaceholderText);
        _tools.Children.Add(_search);
        _tools.Children.Add(_levels);
        _tools.Margin = new Thickness(6, 0, 6, 12);
        SetRow(_tools, 1);
        Children.Add(_tools);
        _scroll.Content = _shelf;
        SetRow(_scroll, 2);
        Children.Add(_scroll);

        _search.TextChanged += (_, _) => Filter();
        _levels.SelectionChanged += (_, _) => Filter();
        SizeChanged += (_, e) => ArrangeShelf(e.NewSize.Width);
        ArrangeShelf(360);
        Refresh();
    }

    internal void Refresh()
    {
        _shelf.Children.Clear();
        _matches = [];
        _results.ItemsSource = null;
        _title.Text = _topic ?? (_gallery ? Pick("Галерея", "Gallery") : Pick("Рецепты", "Recipes"));
        _topicsButton.IsVisible = _topic is not null;
        var source = _gallery ? _book.Gallery : _book.Recipes;
        var level = _levels.SelectedIndex;
        var candidates = _book.Search(source, _search.Text ?? string.Empty)
            .Where(item => level == 0 || item.Level == level)
            .OrderBy(item => item.Level).ToArray();
        var matches = _topic is null ? candidates : candidates.Where(item => item.Group == _topic).ToArray();
        if (matches.Length == 0 && candidates.Length > 0 && _topic is not null)
        {
            var otherTopics = Label(Pick("Подходящие примеры из других тем", "Matching examples from other topics"));
            otherTopics.Margin = new Thickness(6, 2, 6, 4);
            _shelf.Children.Add(otherTopics);
            matches = candidates;
        }

        _count.Text = matches.Length.ToString();
        if (matches.Length == 0)
        {
            var empty = Label(Pick("Нет примеров с такими условиями.", "No examples match these filters."));
            empty.Margin = new Thickness(8, 12);
            _shelf.Children.Add(empty);
            _shelf.Children.Add(ActionButton(Pick("Сбросить фильтры", "Clear filters"), Reset));
            return;
        }

        if (_topic is null && !_gallery && string.IsNullOrWhiteSpace(_search.Text) && _levels.SelectedIndex == 0)
        {
            var introduction = Label(Pick("Выберите тему или уровень сложности", "Choose a topic or difficulty"));
            introduction.Margin = new Thickness(6, 2, 6, 4);
            _shelf.Children.Add(introduction);
            var cards = new UniformGrid { Columns = TopicColumns(Bounds.Width) };
            foreach (var id in _topics)
            {
                var sample = matches.Single(item => item.Id == id);
                cards.Children.Add(new TopicCard(sample, matches.Count(item => item.Group == sample.Group),
                    () => EnterTopic(sample.Group)));
            }

            _shelf.Children.Add(cards);
            return;
        }

        _matches = matches;
        _results.ItemsSource = matches.Chunk(_columns).ToArray();
        _shelf.Children.Add(_results);
    }

    private UniformGrid? CreateRow(Recipe[]? recipes)
    {
        // A recycled presenter clears its content before it receives the next row.
        if (recipes is null)
        {
            return null;
        }

        var row = new UniformGrid { Columns = _columns, Rows = 1 };
        foreach (var item in recipes)
        {
            row.Children.Add(new RecipeCard(_book, item, _open));
        }

        return row;
    }

    internal bool Back()
    {
        if (_topic is null && string.IsNullOrEmpty(_search.Text) && _levels.SelectedIndex == 0)
        {
            return false;
        }

        var restore = _topic is not null;
        _topic = null;
        Reset();
        if (restore)
        {
            Dispatcher.UIThread.Post(() => _scroll.Offset = _topicsOffset, DispatcherPriority.Loaded);
        }

        return true;
    }

    private void EnterTopic(string group)
    {
        _topicsOffset = _scroll.Offset;
        _topic = group;
        Filter();
    }

    private void Filter()
    {
        Refresh();
        _scroll.Offset = default;
    }

    private void Reset()
    {
        _search.Text = string.Empty;
        _levels.Select(0);
        Filter();
    }

    private static int TopicColumns(double width) => Math.Clamp((int)(width / 186), 1, 4);

    private void ArrangeShelf(double width)
    {
        var narrow = width < 835;
        Margin = narrow ? new Thickness(8, 10, 8, 0) : new Thickness(24, 22, 24, 0);
        _title.FontSize = narrow ? 21 : 29;
        _tools.ColumnDefinitions = new ColumnDefinitions(narrow ? "*" : "*,458");
        SetColumn(_levels, narrow ? 0 : 1);
        SetRow(_levels, narrow ? 1 : 0);
        var columns = Math.Clamp((int)(width / 308), 1, 4);
        if (_columns != columns)
        {
            _columns = columns;
            if (_matches.Length > 0)
            {
                _results.ItemsSource = _matches.Chunk(columns).ToArray();
            }
        }

        foreach (var topics in _shelf.Children.OfType<UniformGrid>())
        {
            topics.Columns = TopicColumns(width);
        }
    }
}
