namespace AppShell.Avalonia.Navigation.Pages;

using System.Runtime.CompilerServices;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using Lifetimes;

// NavigationPage.NavigationStack materializes a bottom-first snapshot after each mutation.
// Avalonia 12 exposes the live Stack through MultiPage.Pages. Only read it synchronously,
// and keep the documented snapshot path for other collection implementations.
internal static class PageStack
{
    // NavigationPage assigns the parent only after all async leave guards finish.
    // Reserve a supplied view across that gap, including calls from other windows.
    private static readonly ConditionalWeakTable<Page, PageOpening> _opening = new();

    internal static bool TryReserve(AppShell host, Page page, PageOpening request) =>
        !HasHost(host, page) && _opening.TryAdd(page, request);

    internal static void EndReservation(Page page, PageOpening request)
    {
        if (_opening.TryGetValue(page, out var owner) && ReferenceEquals(owner, request))
        {
            _opening.Remove(page);
        }
    }

    internal static bool IsPageOwned(AppShell host, Page page) =>
        _opening.TryGetValue(page, out _) || HasHost(host, page);

    internal static bool HasHost(AppShell host, Page page)
    {
        if (page.Parent is not null || page.Navigation is not null)
        {
            return true;
        }

        var items = host.NavigationItems;
        for (var index = 0; index < items.Count; index++)
        {
            var section = items[index].Section;
            if (section.HasStackPage(page) || section.ModalStack.Contains(page))
            {
                return true;
            }
        }

        return false;
    }

    internal static Task ApplyAsync(NavigationPage section, Page target, PageOperation operation,
        ShellPageTransitions? transitions)
    {
        if (operation == PageOperation.Push)
        {
            return transitions is null ? section.PushAsync(target) : section.PushAsync(target, transitions.Forward);
        }

        return transitions is null ? section.ReplaceAsync(target) : section.ReplaceAsync(target, transitions.Forward);
    }

    internal static Page? FindReusable(NavigationPage section, PageLifetimes pages, ShellPageRequest request,
        ShellPageKey key, ShellPageReuse reuse)
    {
        bool Matches(Page? page) =>
            pages.GetEntry(page) is { Options: { } options } entry &&
            ReferenceEquals(entry.Destination, request.Destination) &&
            ReferenceEquals(options.Group, request.Options?.Group) && options.Key == key;

        if (section.CurrentPage is { } current && Matches(current))
        {
            return current;
        }

        if (reuse == ShellPageReuse.PopToExisting)
        {
            var stack = section.NavigationStack;
            for (var index = stack.Count - 1; index >= 0; index--)
            {
                if (Matches(stack[index]))
                {
                    return stack[index];
                }
            }
        }

        return null;
    }

    extension(NavigationPage section)
    {
        internal Page? StackTop
        {
            get
            {
                if (section.Pages is Stack<Page> stack)
                {
                    stack.TryPeek(out var page);
                    // During a bulk pop Avalonia removes entries before it publishes the next Content.
                    // An event raised mid-pop must see the same snapshot as the native navigation API.
                    if (!section.IsNavigating || ReferenceEquals(page, section.Content))
                    {
                        return page;
                    }
                }

                return section.NavigationStack.LastOrDefault();
            }
        }

        internal bool HasStackPage(Page page)
        {
            if (section.Pages is Stack<Page> stack)
            {
                return stack.TryPeek(out var top) && (ReferenceEquals(top, page) || stack.Contains(page));
            }

            return section.NavigationStack.Contains(page);
        }

        internal bool IsPreviousPage(Page? destination)
        {
            if (section.Pages is Stack<Page> stack)
            {
                using var pages = stack.GetEnumerator();
                return pages.MoveNext() && pages.MoveNext() && ReferenceEquals(destination, pages.Current);
            }

            var snapshot = section.NavigationStack;
            return snapshot.Count > 1 && ReferenceEquals(snapshot[^2], destination);
        }
    }
}
