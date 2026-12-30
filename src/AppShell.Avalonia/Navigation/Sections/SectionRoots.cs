namespace AppShell.Avalonia.Navigation.Sections;

using global::Avalonia;
using System.Runtime.CompilerServices;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class SectionRoots
{
    private static readonly AsyncLocal<RootCreation?> _creating = new();
    internal static RootCreation? CurrentCreation => _creating.Value;
    private readonly Dictionary<ShellSection, RootCreation> _openingRoots = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<RootCreation> _rootCreations = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<ShellSection> _loadedRoots = new(ReferenceEqualityComparer.Instance);
    private ConditionalWeakTable<ShellSection, RootSnapshot>? _snapshots;

    private readonly Dictionary<ShellSection, TaskCompletionSource<NavigationResult>> _rootResets =
        new(ReferenceEqualityComparer.Instance);

    private readonly NavigationContext _session;

    internal SectionRoots(NavigationContext session)
    {
        _session = session;
    }

    internal static bool IsCreatingFor(CancellationToken owner) =>
        _creating.Value is { } current && current.Owner == owner && !current.Finished.Task.IsCompleted;

    internal Task[] PendingCreations() => _rootCreations.Select(root => root.Finished.Task).ToArray();

    internal Task<NavigationResult> WaitForRootAsync(ShellSection section, bool isBack, CancellationToken token)
    {
        var task = EnsureSectionRootAsync(section, isBack);
        if (task.IsCompleted || !_openingRoots.TryGetValue(section, out var opening))
        {
            return task.WaitAsync(token);
        }

        // A tab can start its root without holding a navigation gate. Only a caller
        // actually awaiting that root depends on the factory.
        if (!WindowWait.TryBegin(_session, out var wait, opening))
        {
            return Task.FromResult(NavigationResult.Rejected);
        }

        var pending = task.WaitAsync(token);
        return wait is null ? pending : wait.UntilAsync(pending);
    }

    internal Task<NavigationResult> EnsureSectionRootAsync(ShellSection section, bool isBack = false)
    {
        if (section.RootPageRequest is not { } request)
        {
            return Task.FromResult(NavigationResult.Completed);
        }

        if (_session.IsDisposed || _session.AttachedShell is not { } host || _session.Attachment is not { } attachment)
        {
            return Task.FromResult(NavigationResult.HostUnavailable);
        }

        if (!host.NavigationItems.Any(item => ReferenceEquals(item.Section, section)))
        {
            return Task.FromResult(NavigationResult.UnknownSection);
        }

        if (_rootResets.TryGetValue(section, out var reset))
        {
            return WaitForSectionResetAsync(section, reset.Task, isBack);
        }

        if (section.HasRoot)
        {
            return Task.FromResult(NavigationResult.Completed);
        }

        if (_openingRoots.TryGetValue(section, out var previous) &&
            ReferenceEquals(request, previous.Request) && !previous.Token.IsCancellationRequested)
        {
            // Direct tab activation can start the root before the navigator takes its gate.
            return ReferenceEquals(_creating.Value, previous)
                ? Task.FromResult(NavigationResult.Rejected)
                : previous.Completion.Task;
        }

        if (!isBack && _session.Pages.IsReleaseQueueFull)
        {
            return Task.FromResult(NavigationResult.QueueFull);
        }

        var opening = new RootCreation(request, attachment, _session.WindowToken);
        _openingRoots[section] = opening;
        _rootCreations.Add(opening);
        if (previous is not null)
        {
            CancelRoot(previous, ReferenceEquals(previous.Attachment, attachment)
                ? NavigationResult.Rejected
                : NavigationResult.HostUnavailable);
        }

        Dispatcher.UIThread.Post(() => _ = CreateRootAsync(host, section, opening));
        return opening.Completion.Task;
    }

    private async Task<NavigationResult> WaitForSectionResetAsync(ShellSection section, Task<NavigationResult> reset,
        bool isBack)
    {
        var attachment = _session.Attachment;
        var result = await reset;
        if (!ReferenceEquals(attachment, _session.Attachment))
        {
            return NavigationResult.HostUnavailable;
        }

        // A second tab change can happen while a native transition delays the reset.
        if (section.Retention == SectionRetention.ReleaseOnLeave &&
            !ReferenceEquals(_session.AttachedShell?.SelectedSection, section))
        {
            return NavigationResult.Rejected;
        }

        return result == NavigationResult.Completed ? await EnsureSectionRootAsync(section, isBack) : result;
    }

    private async Task CreateRootAsync(AppShell host, ShellSection section, RootCreation opening)
    {
        var result = NavigationResult.Rejected;
        ShellPageContent? content = null;
        var retained = false;
        ShellPageGroup? group = null;
        try
        {
            result = CheckRootAvailability(host, section, opening);
            if (result != NavigationResult.Completed || section.HasRoot)
            {
                return;
            }

            if (opening.Request.Options?.Group is { } requestedGroup)
            {
                if (!requestedGroup.TryJoin(_session, recreatingRoot: true))
                {
                    result = NavigationResult.Rejected;
                    return;
                }

                group = requestedGroup;
            }

            if (!opening.Request.TryClaimLifetime())
            {
                result = NavigationResult.Rejected;
                return;
            }

            _creating.Value = opening;
            try
            {
                using var callback = NavigationCallback.EnterRoot(_session);
                content = await opening.Request.CreateAsync(opening.Token);
            }
            finally
            {
                _creating.Value = null;
            }

            result = CheckRootAvailability(host, section, opening);
            if (result != NavigationResult.Completed || section.HasRoot)
            {
                return;
            }

            ArgumentNullException.ThrowIfNull(content);
            ShellPageRequest.ValidateContent(content.Content);
            var page = content.Content as Page ?? new ContentPage { Content = content.Content, Header = content.Title };
            if (content.Content is Page suppliedPage && PageStack.IsPageOwned(host, suppliedPage))
            {
                result = NavigationResult.Rejected;
                return;
            }

            if (_snapshots?.TryGetValue(section, out var saved) == true &&
                ReferenceEquals(saved.Request, opening.Request) &&
                ReferenceEquals(saved.Capture, section.CaptureRootState))
            {
                saved.Restore(page);
                result = CheckRootAvailability(host, section, opening);
                if (result != NavigationResult.Completed || section.HasRoot)
                {
                    return;
                }
            }

            section.Content = page;
            result = CheckRootAvailability(host, section, opening);
            if (result == NavigationResult.Completed && section.NavigationStack.Contains(page))
            {
                _snapshots?.Remove(section);
                _loadedRoots.Add(section);
                group?.MarkOpened();
                retained = _session.Pages.Track(section, page, content, _session.WindowToken,
                    options: opening.Request.Options);
            }
            else
            {
                if (section.NavigationStack.Contains(page))
                {
                    ClearSectionStack(section);
                }
                else if (ReferenceEquals(section.Content, page))
                {
                    section.Content = null;
                }

                if (result == NavigationResult.Completed)
                {
                    result = NavigationResult.Rejected;
                }
            }
        }
        catch (OperationCanceledException) when (opening.Token.IsCancellationRequested)
        {
            result = CheckRootAvailability(host, section, opening);
        }
        catch (Exception exception)
        {
            result = NavigationResult.Rejected;
            if (CheckRootAvailability(host, section, opening) == NavigationResult.Completed)
            {
                host.ReportNavigationFailure(exception);
            }
        }
        finally
        {
            if (!retained)
            {
                var order = (object?)group ?? section;
                _session.Pages.Discard(content?.Lifetime, order);
                _session.Pages.Discard(group?.Leave(), order);
            }

            if (_openingRoots.TryGetValue(section, out var current) && ReferenceEquals(current, opening))
            {
                _openingRoots.Remove(section);
            }

            _rootCreations.Remove(opening);
            opening.Cancellation.Dispose();
            opening.Completion.TrySetResult(result);
            opening.Finished.TrySetResult();
        }
    }

    private NavigationResult CheckRootAvailability(AppShell host, ShellSection section, RootCreation opening)
    {
        if (_session.IsDisposed || !ReferenceEquals(host, _session.AttachedShell) ||
            !ReferenceEquals(opening.Attachment, _session.Attachment))
        {
            return NavigationResult.HostUnavailable;
        }

        if (!host.NavigationItems.Any(item => ReferenceEquals(item.Section, section)))
        {
            return NavigationResult.UnknownSection;
        }

        return opening.Token.IsCancellationRequested || !ReferenceEquals(section.RootPageRequest, opening.Request) ||
               !_openingRoots.TryGetValue(section, out var current) || !ReferenceEquals(current, opening)
            ? NavigationResult.Rejected
            : NavigationResult.Completed;
    }

    internal void ReconcileOpeningRoots(AppShell host)
    {
        if (_openingRoots.Count == 0)
        {
            return;
        }

        foreach (var (section, opening) in _openingRoots.ToArray())
        {
            if (!_openingRoots.TryGetValue(section, out var current) || !ReferenceEquals(current, opening))
            {
                continue;
            }

            var result = CheckRootAvailability(host, section, opening);
            if (result != NavigationResult.Completed)
            {
                _openingRoots.Remove(section);
                CancelRoot(opening, result);
            }
        }
    }

    internal void ReleaseOnLeave(ShellSection section)
    {
        if (section.RootPageRequest is not { IsDeferred: true } request)
        {
            return;
        }

        if (_openingRoots.Remove(section, out var opening))
        {
            CancelRoot(opening, NavigationResult.Rejected);
        }

        if (section.CaptureRootState is { } capture && _loadedRoots.Contains(section) &&
            section.NavigationStack is [var root, ..])
        {
            try
            {
                var restore = capture(root);
                (_snapshots ??= new()).AddOrUpdate(section, new RootSnapshot(request, capture, restore));
            }
            catch (Exception error)
            {
                // Keep the original root if discarding it would lose the user's data.
                _session.AttachedShell?.ReportNavigationFailure(error);
                return;
            }
        }

        if (_loadedRoots.Remove(section))
        {
            _session.ClearForward(section);
            ClearSectionStack(section);
        }
    }

    internal void ReconcileLoadedRoots(AppShell? host)
    {
        if (_loadedRoots.Count == 0)
        {
            return;
        }

        foreach (var section in _loadedRoots.ToArray())
        {
            if (host is not null && host.NavigationItems.Any(item => ReferenceEquals(item.Section, section)))
            {
                continue;
            }

            _loadedRoots.Remove(section);
            ClearSectionStack(section);
        }
    }

    private void ClearSectionStack(ShellSection section)
    {
        if (_rootResets.ContainsKey(section))
        {
            return;
        }

        if (!section.IsNavigating && section.ModalStack.Count == 0)
        {
            ClearNavigationPages(section);
            return;
        }

        var reset = new TaskCompletionSource<NavigationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _rootResets.Add(section, reset);
        if (section.IsNavigating)
        {
            section.PropertyChanged += OnSectionReadyToClear;
        }
        else
        {
            _ = CompleteSectionResetAsync(section, reset);
        }
    }

    private static void ClearNavigationPages(ShellSection section)
    {
        foreach (var page in section.NavigationStack.Reverse().ToArray())
        {
            section.RemovePage(page);
        }

        section.Content = null;
    }

    private void OnSectionReadyToClear(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property != NavigationPage.IsNavigatingProperty ||
            sender is not ShellSection { IsNavigating: false } section ||
            !_rootResets.TryGetValue(section, out var reset))
        {
            return;
        }

        section.PropertyChanged -= OnSectionReadyToClear;
        _ = CompleteSectionResetAsync(section, reset);
    }

    private async Task CompleteSectionResetAsync(ShellSection section, TaskCompletionSource<NavigationResult> reset)
    {
        try
        {
            if (section.ModalStack.LastOrDefault() is { } modal)
            {
                // A detached section cannot present a confirmation for its declarative guard.
                using var guardCancellation =
                    PageLeaveGuard.ObserveCancellation(_session.Pages, modal, new CancellationToken(canceled: true));
                await section.PopAllModalsAsync(transition: null);
            }

            ClearNavigationPages(section);
            reset.TrySetResult(NavigationResult.Completed);
        }
        catch (Exception exception)
        {
            reset.TrySetResult(NavigationResult.Rejected);
            _session.AttachedShell?.ReportNavigationFailure(exception);
        }
        finally
        {
            _rootResets.Remove(section);
        }
    }

    internal void CancelOpeningRoots()
    {
        if (_openingRoots.Count == 0)
        {
            return;
        }

        var openingRoots = _openingRoots.Values.ToArray();
        _openingRoots.Clear();
        foreach (var opening in openingRoots)
        {
            CancelRoot(opening, NavigationResult.HostUnavailable);
        }
    }

    private void CancelRoot(RootCreation creation, NavigationResult result)
    {
        creation.Completion.TrySetResult(result);
        if (creation.Token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            creation.Cancellation.Cancel();
        }
        catch (AggregateException exception)
        {
            _session.Pages.ReportFailure(exception);
        }
    }
}
