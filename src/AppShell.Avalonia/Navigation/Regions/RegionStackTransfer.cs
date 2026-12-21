namespace AppShell.Avalonia.Navigation.Regions;

using Lifetimes;
using Session;
using global::Avalonia.Controls;

/// <summary>Moves an idle stack between templates without recreating its page objects.</summary>
internal static class RegionStackTransfer
{
    private const string InvalidTransfer =
        "Reattaching a region requires an empty host and an idle stack without native modals.";

    internal static void Move(PageLifetimes lifetimes, NavigationPage previous, NavigationPage next,
        ActiveStackObserver? observer)
    {
        if (previous.IsNavigating || next.IsNavigating || next.StackDepth != 0 ||
            previous.ModalStack.Count != 0 || next.ModalStack.Count != 0)
        {
            throw new InvalidOperationException(InvalidTransfer);
        }

        // A failed precondition must leave in-flight Forward tracking intact.
        // Ignore the synthetic RemovePage/InsertPage events only while actually moving pages.
        var forward = observer?.TakeHistory(previous);
        try
        {
            MovePages(lifetimes, previous, next);
        }
        catch
        {
            observer?.RestoreHistory(previous, forward);
            throw;
        }

        observer?.RestoreHistory(next, forward);
    }

    private static void MovePages(PageLifetimes lifetimes, NavigationPage previous, NavigationPage next)
    {
        var history = previous.NavigationStack;
        lifetimes.StopObserving(previous);
        if (history.Count == 0)
        {
            return;
        }

        try
        {
            // Remove hidden pages first so the old host never presents an intermediate page.
            foreach (var page in history)
            {
                var depth = previous.StackDepth;
                try
                {
                    previous.RemovePage(page);
                }
                catch (Exception error) when (previous.StackDepth == depth - 1)
                {
                    lifetimes.ReportFailure(error);
                }
            }

            next.Content = history[^1];
            for (var index = 0; index < history.Count - 1; index++)
            {
                var page = history[index];
                try
                {
                    next.InsertPage(page, history[^1]);
                }
                catch (Exception error) when (next.NavigationStack.Contains(page))
                {
                    lifetimes.ReportFailure(error);
                }
            }
        }
        finally
        {
            lifetimes.ReconcileTransfer(previous, next, history);
        }
    }
}
