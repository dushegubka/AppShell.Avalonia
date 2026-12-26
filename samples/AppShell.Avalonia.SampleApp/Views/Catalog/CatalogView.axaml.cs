namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Controls.Catalog;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.SampleApp.Views.Playground;
using global::AppShell.Avalonia.SampleApp.Views.Showcase;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;

public sealed partial class CatalogView : UserControl, IAsyncDisposable
{
    private readonly Handbook _book = new();
    private readonly Dictionary<ShellSection, Grid> _hosts;
    private Control? _active;
    private bool _ready;
    private bool _activationPending;

    public CatalogView()
    {
        InitializeComponent();
        _hosts = new()
        {
            [Overview] = OverviewHost,
            [Gallery] = GalleryHost,
            [Playground] = PlaygroundHost,
            [Recipes] = RecipesHost,
            [Showcase] = ShowcaseHost,
            [Favorites] = FavoritesHost
        };
        DataContext = null;
        SizeChanged += (_, e) => SearchLabel.IsVisible = e.NewSize.Width >= 640;
        AddHandler(KeyDownEvent, HandleKeys, RoutingStrategies.Tunnel);
        AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.RequestedThemeVariant = ThemeVariant.Light;
                top.BackRequested += SystemBack;
            }
        };
        DetachedFromVisualTree += (_, e) =>
        {
            if (e.RootVisual is TopLevel top)
            {
                top.BackRequested -= SystemBack;
            }
        };
        Translate();
        _ready = true;
        var initial = App.InitialRecipe is { } slug
            ? _book.Recipes.FirstOrDefault(item => item.Slug == slug)
            : null;
        if (initial is not null)
        {
            Open(initial);
        }
        else
        {
            Shell.SelectedItem = App.StartWithPlayground ? Playground : Overview;
            Activate();
        }
    }

    private void Translate()
    {
        Overview.Header = Pick("Обзор", "Overview");
        Gallery.Header = Pick("Галерея", "Gallery");
        Recipes.Header = Pick("Рецепты", "Recipes");
        Playground.Header = Pick("Конструктор", "Playground");
        Showcase.Header = Pick("Витрина", "Showcase");
        Favorites.Header = Pick("Избранное", "Favorites");
        Resources["AppShell.NavigationOverflowLabel"] = Pick("Ещё", "More");
        Language.Content = Pick("EN", "RU");
        SearchLabel.Text = Pick("Поиск    Ctrl K", "Search    Ctrl K");
        global::Avalonia.Automation.AutomationProperties.SetName(Find, Pick("Поиск", "Search"));
        global::Avalonia.Automation.AutomationProperties.SetName(Language, Pick("English", "Русский"));
    }

    private void ChangeSection(ArtworkKind kind)
    {
        Shell.SelectedItem = kind switch
        {
            ArtworkKind.Gallery => Gallery,
            ArtworkKind.Playground => Playground,
            ArtworkKind.Recipes => Recipes,
            ArtworkKind.Showcase => Showcase,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    private void SelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        if (!_ready || _activationPending || !ReferenceEquals(args.Source, Shell))
        {
            return;
        }

        // Several selections can arrive before the browser paints. Build only the final page.
        if (TopLevel.GetTopLevel(this) is not { } top)
        {
            Activate();
            return;
        }

        _activationPending = true;
        top.RequestAnimationFrame(_ =>
        {
            if (_activationPending)
            {
                Activate();
            }
        });
    }

    private void Activate()
    {
        _activationPending = false;
        if (Shell.SelectedItem is not ShellSection section)
        {
            return;
        }

        var host = _hosts[section];
        if (host.Children.Count == 0)
        {
            Control page = section == Overview ? new OverviewPage(_book, ChangeSection, Open, Search) :
                section == Playground ? new PlaygroundView() :
                section == Showcase ? new ShowcaseView() :
                section == Favorites ? new FavoritesPage(_book, Open) :
                new LibraryPage(_book, section == Gallery);
            if (page is LibraryPage libraryPage)
            {
                libraryPage.DetailChanged += DeferBackHandler;
                libraryPage.ExpandedChanged += Expand;
            }

            host.Children.Add(page);
        }

        _active = host.Children[0];
        DeferBackHandler();
        if (_active is OverviewPage overview)
        {
            overview.Refresh();
        }
        else if (_active is FavoritesPage favorites)
        {
            favorites.Refresh();
        }
        else if (_active is LibraryPage library)
        {
            library.Refresh();
        }
    }

    private void Expand(bool expanded)
    {
        if (Shell.SelectedSection?.CurrentPage is { } page)
        {
            global::AppShell.Avalonia.Controls.AppShell.SetIsNavigationVisible(page, !expanded);
        }

        AppBar.IsVisible = !expanded;
    }

    private void Open(Recipe item) => Open(item, false);

    private void Open(Recipe item, bool showCode)
    {
        CloseSearch();
        Shell.SelectedItem = _book.IsFeatured(item.Id) ? Gallery : Recipes;
        Activate();
        if (_active is LibraryPage library)
        {
            library.Open(item, showCode: showCode);
        }
    }

    private void SearchClicked(object? sender, RoutedEventArgs args) => Search();

    private void Search()
    {
        if (SearchHost.IsVisible || !AppBar.IsVisible)
        {
            return;
        }

        var view = new CatalogSearch(_book, Open, CloseSearch);
        SearchHost.Child = view;
        Shade.IsVisible = true;
        SearchHost.IsVisible = true;
        Dispatcher.UIThread.Post(view.FocusSearch, DispatcherPriority.Input);
    }

    private void CloseSearch()
    {
        if (SearchHost.IsVisible)
        {
            SearchHost.IsVisible = false;
            Shade.IsVisible = false;
            SearchHost.Child = null;
            Find.Focus();
        }
    }

    private void ShadePressed(object? sender, PointerPressedEventArgs args)
    {
        CloseSearch();
        args.Handled = true;
    }

    private void HandleKeys(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.K && args.KeyModifiers == KeyModifiers.Control)
        {
            Search();
            args.Handled = true;
        }
        else if (args.Key == Key.Escape && SearchHost.IsVisible)
        {
            CloseSearch();
            args.Handled = true;
        }
        else if (args.Key == Key.Escape && !AppBar.IsVisible && _active is LibraryPage library)
        {
            args.Handled = library.Back();
        }
    }

    // A native back request must reach the active demo and its overlay host first.
    private void DeferBackHandler()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.BackRequested -= SystemBack;
                top.BackRequested += SystemBack;
            }
        });
    }

    private void SystemBack(object? sender, RoutedEventArgs args)
    {
        if (args.Handled)
        {
            return;
        }

        if (SearchHost.IsVisible)
        {
            CloseSearch();
            args.Handled = true;
        }
        else if (_active is LibraryPage library)
        {
            args.Handled = library.Back();
        }
        else if (_active is ShowcaseView showcase)
        {
            args.Handled = showcase.TryBack();
        }
    }

    private async void LanguageClicked(object? sender, RoutedEventArgs args)
    {
        var current = (_active as LibraryPage)?.Current;
        Language.IsEnabled = false;
        try
        {
            English = !English;
            Translate();
            await ClearPagesAsync();
            Activate();
            if (_active is LibraryPage library && current is not null)
            {
                library.Open(current);
            }
        }
        finally
        {
            Language.IsEnabled = true;
        }
    }

    public ValueTask DisposeAsync() => ClearPagesAsync();

    private async ValueTask ClearPagesAsync()
    {
        _activationPending = false;
        _active = null;
        foreach (var host in _hosts.Values)
        {
            var previous = host.Children.FirstOrDefault();
            host.Children.Clear();
            if (previous is IAsyncDisposable disposable)
            {
                await disposable.DisposeAsync();
            }
        }
    }
}
