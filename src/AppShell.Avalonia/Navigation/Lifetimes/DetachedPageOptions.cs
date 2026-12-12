namespace AppShell.Avalonia.Navigation.Lifetimes;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class DetachedPageOptions
{
    private readonly ConditionalWeakTable<Page, ShellPageOptions> _pages = new();

    public DetachedPageOptions(ShellSection section)
    {
        section.PageRemoved += OnPageRemoved;
        section.PropertyChanged += OnSectionChanged;
    }

    public ShellPageOptions? Find(Page page) => _pages.TryGetValue(page, out var options) ? options : null;

    public void Remember(Page page, ShellPageOptions options) => _pages.AddOrUpdate(page, options);

    public void StopObserving(ShellSection section)
    {
        section.PageRemoved -= OnPageRemoved;
        section.PropertyChanged -= OnSectionChanged;
    }

    private void OnPageRemoved(object? sender, PageRemovedEventArgs args) => _pages.Remove(args.Page);

    private void OnSectionChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not ShellSection { IsNavigating: false } section ||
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
