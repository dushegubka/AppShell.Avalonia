namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Controls.Catalog;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static CatalogRows;

internal sealed class FavoritesPage : Grid
{
    private readonly Handbook _book;
    private readonly Action<Recipe, bool> _open;
    private readonly FilterTabs _tabs = new(false);
    private readonly StackPanel _list = new();
    private readonly TextBlock _title = Label("", 28, true);
    private readonly StackPanel _preview = new() { Spacing = 16, Margin = new Thickness(24), MaxWidth = 460 };
    private readonly Border _divider = new() { BorderBrush = Line, BorderThickness = new Thickness(1, 0, 0, 0) };
    private Recipe? _selection;
    private bool _wide;

    internal FavoritesPage(Handbook book, Action<Recipe, bool> open)
    {
        _book = book;
        _open = open;
        Margin = new Thickness(16);
        RowDefinitions = new RowDefinitions("Auto,Auto,*");
        ColumnDefinitions = new ColumnDefinitions("*,*");
        SetColumnSpan(_title, 2);
        _title.Margin = new Thickness(0, 0, 0, 14);
        Children.Add(_title);
        _tabs.MaxWidth = 390;
        _tabs.HorizontalAlignment = HorizontalAlignment.Left;
        _tabs.Margin = new Thickness(0, 0, 0, 18);
        SetRow(_tabs, 1);
        SetColumnSpan(_tabs, 2);
        Children.Add(_tabs);
        var scroll = new ScrollViewer { Content = _list };
        SetRow(scroll, 2);
        Children.Add(scroll);
        _divider.Child = new ScrollViewer { Content = _preview };
        SetColumn(_divider, 1);
        SetRow(_divider, 2);
        Children.Add(_divider);

        SizeChanged += (_, args) =>
        {
            _wide = args.NewSize.Width >= 760;
            _tabs.Width = Math.Min(390, args.NewSize.Width);
            SetColumnSpan(scroll, _wide ? 1 : 2);
            Refresh();
        };
        _tabs.SelectionChanged += (_, _) => Refresh();
        Refresh();
    }

    internal void Refresh()
    {
        _list.Children.Clear();
        _preview.Children.Clear();
        var items = _book.Favorites.Where(item => _tabs.SelectedIndex == 0 ||
                                                  (_tabs.SelectedIndex == 1) == _book.IsFeatured(item.Id)).ToList();
        _title.Text = Pick("Избранное", "Favorites") + "   " + items.Count;
        _divider.IsVisible = _wide && items.Count > 0;
        if (items.Count == 0)
        {
            _selection = null;
            _list.Children.Add(Label(Pick("Нажмите звезду рядом с примером, чтобы сохранить его здесь.",
                "Star an example to save it here.")));
            return;
        }

        if (_selection is null || !items.Contains(_selection))
        {
            _selection = items[0];
        }

        foreach (var item in items)
        {
            _list.Children.Add(Row(_book, item, Choose, Refresh, _wide && item == _selection));
        }

        if (!_wide)
        {
            return;
        }

        var current = _selection;
        _preview.Children.Add(new Artwork
        {
            Kind = _book.IsFeatured(current.Id) ? ArtworkKind.Gallery : ArtworkKind.Recipes,
            Width = 260, Height = 190, HorizontalAlignment = HorizontalAlignment.Center
        });
        _preview.Children.Add(Label(current.Title, 25, true));
        _preview.Children.Add(Label(current.CanRun ? current.Description : current.PlatformMessage));
        var demo = ActionButton(Pick("Открыть демо", "Open demo"), () => _open(current, false));
        demo.IsEnabled = current.CanRun;
        demo.Classes.Clear();
        demo.Classes.Add("primary");
        _preview.Children.Add(new WrapPanel
        {
            Children = { demo, ActionButton(Pick("Код", "Code"), () => _open(current, true)) }
        });
    }

    private void Choose(Recipe item)
    {
        if (!_wide)
        {
            _open(item, false);
            return;
        }

        _selection = item;
        Refresh();
    }
}
