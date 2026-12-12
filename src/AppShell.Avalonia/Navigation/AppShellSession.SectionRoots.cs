namespace AppShell.Avalonia.Navigation;

using global::AppShell.Avalonia.Controls;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;

public sealed partial class AppShellSession
{
    private readonly Dictionary<ShellSection, RootCreation> _openingRoots = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<RootCreation> _rootCreations = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<ShellSection> _loadedRoots = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ShellSection, TaskCompletionSource<NavigationResult>> _rootResets =
        new(ReferenceEqualityComparer.Instance);

    private Task<NavigationResult> EnsureSectionRootAsync(ShellSection section)
    {
        if (section.RootPageRequest is not { } request)
        {
            return Task.FromResult(NavigationResult.Completed);
        }

        if (_disposed || _host is not { } host || _attachment is not { } attachment)
        {
            return Task.FromResult(NavigationResult.HostUnavailable);
        }

        if (!host.NavigationItems.Any(item => ReferenceEquals(item.Section, section)))
        {
            return Task.FromResult(NavigationResult.UnknownSection);
        }

        if (_rootResets.TryGetValue(section, out var reset))
        {
            return WaitForSectionResetAsync(section, reset.Task);
        }

        if (HasRoot(section))
        {
            return Task.FromResult(NavigationResult.Completed);
        }

        if (_openingRoots.TryGetValue(section, out var previous) &&
            ReferenceEquals(request, previous.Request) && !previous.Token.IsCancellationRequested)
        {
            return previous.Completion.Task;
        }

        var opening = new RootCreation(request, attachment);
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

    private async Task<NavigationResult> WaitForSectionResetAsync(ShellSection section, Task<NavigationResult> reset)
    {
        var result = await reset;
        return result == NavigationResult.Completed ? await EnsureSectionRootAsync(section) : result;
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
            if (result != NavigationResult.Completed || HasRoot(section))
            {
                return;
            }

            if (opening.Request.Options?.Group is { } requestedGroup)
            {
                if (!requestedGroup.TryJoin(this, recreatingRoot: true))
                {
                    result = NavigationResult.Rejected;
                    return;
                }

                group = requestedGroup;
            }

            content = await opening.Request.CreateAsync(opening.Token);
            result = CheckRootAvailability(host, section, opening);
            if (result != NavigationResult.Completed || HasRoot(section))
            {
                return;
            }

            ArgumentNullException.ThrowIfNull(content);
            ArgumentNullException.ThrowIfNull(content.Content);
            var page = content.Content as Page ?? new ContentPage { Content = content.Content, Header = content.Title };
            if (content.Content is Page suppliedPage && IsPageOwned(host, suppliedPage))
            {
                result = NavigationResult.Rejected;
                return;
            }

            section.Content = page;
            result = CheckRootAvailability(host, section, opening);
            if (result == NavigationResult.Completed && section.NavigationStack.Contains(page))
            {
                _loadedRoots.Add(section);
                group?.MarkOpened();
                retained = _pageLifetimes.Track(section, page, content, _windowLifetime.Token,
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
                _pageLifetimes.Discard(content?.Lifetime);
                _pageLifetimes.Discard(group?.Leave());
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
        if (_disposed || !ReferenceEquals(host, _host) || !ReferenceEquals(opening.Attachment, _attachment))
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

    private void ReconcileOpeningRoots(AppShell host)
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

    private void ReconcileLoadedRoots(AppShell? host)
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
        if (args.Property != NavigationPage.IsNavigatingProperty || sender is not ShellSection { IsNavigating: false } section ||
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
                using var guardCancellation = PageLeaveGuard.ObserveCancellation(modal, new CancellationToken(canceled: true));
                await section.PopAllModalsAsync(transition: null);
            }

            ClearNavigationPages(section);
            reset.TrySetResult(NavigationResult.Completed);
        }
        catch (Exception exception)
        {
            reset.TrySetResult(NavigationResult.Rejected);
            _host?.ReportNavigationFailure(exception);
        }
        finally
        {
            _rootResets.Remove(section);
        }
    }

    private void CancelOpeningRoots()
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
            _pageLifetimes.ReportFailure(exception);
        }
    }

    private static bool HasRoot(ShellSection section) =>
        section.Content is not null || section.NavigationStack.Count > 0;

    private sealed class RootCreation
    {
        public RootCreation(ShellPageRequest request, CancellationTokenSource attachment)
        {
            Request = request;
            Attachment = attachment;
            Cancellation = CancellationTokenSource.CreateLinkedTokenSource(attachment.Token);
            Token = Cancellation.Token;
        }

        public ShellPageRequest Request { get; }
        public CancellationTokenSource Attachment { get; }
        public CancellationTokenSource Cancellation { get; }
        public CancellationToken Token { get; }
        public TaskCompletionSource<NavigationResult> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
