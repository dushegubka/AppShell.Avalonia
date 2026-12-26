namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Catalog;

internal sealed class LibraryPage : Grid, IAsyncDisposable
{
    private readonly Handbook _book;
    private readonly RecipeShelf _directory;
    private readonly bool _gallery;
    private ExampleView? _detail;
    private bool _expanded;
    private int _favoritesVersion;
    internal event Action? DetailChanged;
    internal event Action<bool>? ExpandedChanged;
    internal Recipe? Current { get; private set; }

    internal LibraryPage(Handbook book, bool gallery)
    {
        _book = book;
        _gallery = gallery;
        _directory = new RecipeShelf(book, gallery, item => Open(item));
        _favoritesVersion = book.FavoritesVersion;
        Children.Add(_directory);
    }

    internal void Refresh()
    {
        if (_detail is null && _favoritesVersion != _book.FavoritesVersion)
        {
            _favoritesVersion = _book.FavoritesVersion;
            _directory.Refresh();
        }
    }

    internal void Open(Recipe recipe, bool remember = true, bool showCode = false)
    {
        if (Current == recipe && !showCode)
        {
            return;
        }

        var view = new ExampleView(_book, recipe, _gallery, showCode);
        _ = ClearDetail();
        if (remember)
        {
            _book.Remember(recipe);
        }

        Current = recipe;
        _directory.IsVisible = false;
        _detail = view;
        view.BackRequested += OnBack;
        view.ExpandedChanged += OnExpand;
        Children.Add(view);
        DetailChanged?.Invoke();
    }

    internal bool Back()
    {
        if (_detail is null)
        {
            return _directory.Back();
        }

        if (_expanded)
        {
            _detail.SetExpanded(false);
            return true;
        }

        _ = ClearDetail();
        _directory.IsVisible = true;
        Refresh();
        return true;
    }

    private void OnBack(object? sender, EventArgs args) => Back();

    private void OnExpand(bool expanded)
    {
        _expanded = expanded;
        ExpandedChanged?.Invoke(expanded);
    }

    private ValueTask ClearDetail()
    {
        if (_detail is not { } old)
        {
            return ValueTask.CompletedTask;
        }

        if (_expanded)
        {
            OnExpand(false);
        }

        _detail = null;
        Current = null;
        old.BackRequested -= OnBack;
        old.ExpandedChanged -= OnExpand;
        Children.Remove(old);
        return old.DisposeAsync();
    }

    public ValueTask DisposeAsync() => ClearDetail();
}
