namespace AppShell.Avalonia.Navigation.Pages;

using global::Avalonia.Controls;

// NavigationPage.NavigationStack materializes a bottom-first snapshot after each mutation.
// Avalonia 12 exposes the live Stack through MultiPage.Pages. Only read it synchronously,
// and keep the documented snapshot path for other collection implementations.
internal static class PageStack
{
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
