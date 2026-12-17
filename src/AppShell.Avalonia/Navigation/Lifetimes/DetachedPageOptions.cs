namespace AppShell.Avalonia.Navigation.Lifetimes;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;

internal sealed class DetachedPageOptions
{
    private readonly ConditionalWeakTable<Page, OwnedPage> _pages = new();

    public DetachedPageOptions(NavigationPage section)
    {
        section.PageRemoved += OnPageRemoved;
        section.PropertyChanged += OnSectionChanged;
    }

    public OwnedPage? Find(Page page) => _pages.TryGetValue(page, out var entry) ? entry : null;

    public void Remember(Page page, OwnedPage entry)
    {
        // Keep only the identity and options, never the closing scope or leave callback.
        _pages.AddOrUpdate(page, entry is { Scope: null, Guard: null }
            ? entry
            : entry with { Scope = null, Guard = null });
    }

    public void StopObserving(NavigationPage section)
    {
        section.PageRemoved -= OnPageRemoved;
        section.PropertyChanged -= OnSectionChanged;
    }

    private void OnPageRemoved(object? sender, PageRemovedEventArgs args) => _pages.Remove(args.Page);

    private void OnSectionChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not NavigationPage { IsNavigating: false } section ||
            args.Property != NavigationPage.IsNavigatingProperty && args.Property != NavigationPage.ContentProperty)
        {
            return;
        }

        foreach (var (page, _) in _pages)
        {
            if (!section.NavigationStack.Contains(page))
            {
                _pages.Remove(page);
            }
        }
    }
}
