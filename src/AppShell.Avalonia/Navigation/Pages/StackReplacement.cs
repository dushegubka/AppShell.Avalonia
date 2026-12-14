namespace AppShell.Avalonia.Navigation.Pages;

using System.Runtime.ExceptionServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Session;

/// <summary>Capture the original history before invoking a user factory. Never pop through hidden pages.</summary>
internal sealed class StackReplacement
{
    private readonly NavigationPage _section;
    private readonly IReadOnlyList<Page> _original;
    private readonly NavigationContext _session;
    private readonly CancellationToken _lifetime;
    private readonly CancellationToken _windowLifetime;

    internal StackReplacement(NavigationPage section, NavigationContext session, CancellationToken lifetime)
    {
        _section = section;
        _session = session;
        // A failed native removal can leave a stale snapshot until the next stack change.
        _original = section.StackDepth == 1 && section.NavigationStack.Count != 1 && section.CurrentPage is { } root
            ? [root]
            : section.NavigationStack;
        _windowLifetime = session.WindowToken;
        _lifetime = lifetime;
    }

    internal bool IsUnchanged()
    {
        if (_section.ModalStack.Count != 0 || _section.StackDepth != _original.Count)
        {
            return false;
        }

        if (_original.Count == 1)
        {
            return ReferenceEquals(_section.CurrentPage, _original[0]);
        }

        var current = _section.NavigationStack;
        for (var index = 0; index < _original.Count; index++)
        {
            if (!ReferenceEquals(current[index], _original[index]))
            {
                return false;
            }
        }

        return true;
    }

    internal void Attach(Page origin, Page target)
    {
        _session.PendingRoot = target;
        if (_session.Pages.FindLeaveCallback(origin) is { } callback)
        {
            callback.NavigationToken = _lifetime;
        }

        origin.Navigating += CheckHiddenPagesAsync;
    }

    internal void Detach(Page origin)
    {
        _session.PendingRoot = null;
        origin.Navigating -= CheckHiddenPagesAsync;
        if (_session.Pages.FindLeaveCallback(origin) is { } callback)
        {
            callback.NavigationToken = null;
        }
    }

    private async Task CheckHiddenPagesAsync(NavigatingFromEventArgs args)
    {
        // Avalonia has already asked the top page. RemovePage does not ask hidden pages.
        for (var index = _original.Count - 2; index >= 0 && !args.Cancel; index--)
        {
            if (_lifetime.IsCancellationRequested)
            {
                args.Cancel = true;
                return;
            }

            var page = _original[index];
            if (_session.Regions is { } regions)
            {
                await Regions.RegionGuards.CheckChildrenAsync(regions, page, args, _lifetime);
            }

            if (_session.Pages.FindLeaveCallback(page) is { } guard)
            {
                await guard.CheckAsync(args, _lifetime);
            }

            if (!args.Cancel && !await PageLeaveGuard.CanLeaveAsync(page, _lifetime))
            {
                args.Cancel = true;
            }
        }

        args.Cancel |= !IsUnchanged();
    }

    internal async Task<NavigationResult> FinishAsync(Task<NavigationResult> navigation, Page target)
    {
        NavigationResult result;
        Exception? failure = null;
        try
        {
            result = await navigation;
        }
        catch (Exception error) when (_section.NavigationStack.Contains(target))
        {
            // The outgoing page may already have released its scope. Finish the committed
            // replacement before surfacing the original navigation failure.
            failure = error;
            result = NavigationResult.Completed;
        }

        // Detaching the shell during a transition does not undo the native replacement.
        if (result == NavigationResult.Rejected || !_section.NavigationStack.Contains(target))
        {
            return result;
        }

        for (var index = _original.Count - 2; index >= 0; index--)
        {
            // A navigation callback can push another page above the new root.
            // Avalonia ignores RemovePage while that transition is running.
            while (_section.IsNavigating && !_windowLifetime.IsCancellationRequested)
            {
                await WaitForTransitionAsync();
            }

            var page = _original[index];
            var depth = _section.StackDepth;
            if (_section.IsNavigating || !IsBelowTarget(index, target, depth))
            {
                break;
            }

            try
            {
                _section.RemovePage(page);
            }
            catch (Exception error)
            {
                if (_section.StackDepth < depth || !_section.NavigationStack.Contains(page))
                {
                    _session.Pages.Release(page);
                }

                if (failure is null)
                {
                    failure = error;
                }
                else
                {
                    ReportSecondaryFailure(error);
                }
            }
        }

        if (failure is not null)
        {
            RefreshBackAfterFailure();
            ExceptionDispatchInfo.Throw(failure);
        }

        return _section.NavigationStack is [var root, ..] && ReferenceEquals(root, target)
            ? result
            : NavigationResult.Rejected;
    }

    private bool IsBelowTarget(int index, Page target, int depth)
    {
        // The original entries are removed by identity. While the target is still on top
        // and depth matches, no new snapshot is needed to remove a hidden original page.
        if (depth == index + 2 && ReferenceEquals(_section.CurrentPage, target) &&
            ReferenceEquals(_original[index].Navigation, _section))
        {
            return true;
        }

        // Avalonia 12.2.1 updates StackDepth before a hidden page's NavigatedFrom,
        // but only invalidates NavigationStack after it returns. If the callback threw,
        // the cached snapshot still includes the removed entries just below the target.
        var stack = _section.NavigationStack;
        var removed = stack.Count - depth;
        return removed >= 0 && index + 1 < depth &&
               ReferenceEquals(stack[index], _original[index]) &&
               ReferenceEquals(stack[index + 1 + removed], target);
    }

    private async Task WaitForTransitionAsync()
    {
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = _windowLifetime.Register(static state =>
            ((TaskCompletionSource)state!).TrySetResult(), ready);
        _section.PropertyChanged += OnTransitionEnded;
        try
        {
            await ready.Task;
        }
        finally
        {
            _section.PropertyChanged -= OnTransitionEnded;
        }

        void OnTransitionEnded(object? sender, AvaloniaPropertyChangedEventArgs args)
        {
            if (args.Property == NavigationPage.IsNavigatingProperty && !_section.IsNavigating)
            {
                ready.TrySetResult();
            }
        }
    }

    private void RefreshBackAfterFailure()
    {
        if (_section.NavigationStack.Count == _section.StackDepth)
        {
            return;
        }

        // A throwing NavigatedFrom prevented PageRemoved from refreshing Back.
        try
        {
            _session.Publish();
        }
        catch (Exception observerError)
        {
            ReportSecondaryFailure(observerError);
        }
    }

    private void ReportSecondaryFailure(Exception error)
    {
        try
        {
            _session.Pages.ReportFailure(error);
        }
        catch (Exception)
        {
            // A diagnostic subscriber must not mask the original navigation failure.
        }
    }
}
