namespace AppShell.Avalonia.Navigation.Pages;

using global::Avalonia.Controls;
using Regions;
using State;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class PageOpening
{
    private const string ReplacementReuse =
        "Reuse is only supported when pushing a page. Remove Reuse from replacement options.";

    private const string MissingReuseKey = "Page reuse requires a key with a non-null value.";
    private static readonly ShellPageTransitions _silent = new(null, null);
    private static readonly Task<NavigationResult> _ignored = Task.FromResult(NavigationResult.Ignored);
    private readonly NavigationContext _session;
    private readonly ShellPageRequest _page;
    private readonly CancellationToken _cancellationToken;
    private readonly Func<NavigationPage, Page, Action>? _bindPage;
    private readonly PageOperation _operation;
    private readonly PageSource _source;
    private ShellSection? _previousSection;

    private PageOptions? Options => _page.Options;

    private PageOpening(NavigationContext session, ShellPageRequest page, CancellationToken cancellationToken,
        Func<NavigationPage, Page, Action>? bindPage, PageOperation operation, PageSource source)
    {
        _session = session;
        _page = page;
        _cancellationToken = cancellationToken;
        _bindPage = bindPage;
        _operation = operation;
        _source = source;
    }

    // Reject incompatible options before waiting for a region or resolving a page registration.
    internal static void ValidateReplacement(PageOperation operation, PageOptions? options)
    {
        if (operation != PageOperation.Push && options is { Reuse: not ShellPageReuse.AlwaysPush })
        {
            throw new ArgumentException(ReplacementReuse, nameof(options));
        }
    }

    internal static Task<NavigationResult> OpenAsync(NavigationContext session, ShellPageRequest page,
        CancellationToken cancellationToken,
        Func<NavigationPage, Page, Action>? bindPage = null, PageOperation operation = PageOperation.Push,
        PageSource source = PageSource.Request)
    {
        ArgumentNullException.ThrowIfNull(page);
        var options = page.Options;
        if (options is { Reuse: not ShellPageReuse.AlwaysPush } && options.Key?.Value is null)
        {
            throw new ArgumentException(MissingReuseKey, nameof(page));
        }

        var opening = new PageOpening(session, page, cancellationToken, bindPage, operation, source);
        // Result openings reserve the key together with their result task in PageResults.
        if (bindPage is null && options is { DuplicatePolicy: not ShellPageDuplicatePolicy.Allow })
        {
            return session.Navigator.PendingOpenings.RunAsync(session, page, operation,
                opening.DispatchAsync,
                static status => status == NavigationResult.Ignored ? _ignored : Task.FromResult(status),
                cancellationToken);
        }

        return opening.DispatchAsync();
    }

    // The caller already owns this stack's navigation gate.
    internal static Task<NavigationResult> ReplayAsync(NavigationContext session, AppShell host,
        PageReplay replay, PageOperation operation, PageOptions? options, Action<Page>? restore,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (replay.Group is { } group)
        {
            options = options is null
                ? new PageOptions { Group = group.Resolve() }
                : options with { Group = group.Resolve() };
        }

        var request = replay.Target.Prepare(session.Navigation, replay.Context, options);
        if (request is null)
        {
            return Task.FromResult(NavigationResult.UnknownPage);
        }

        var opening = new PageOpening(session, request, token, null, operation, RegionPages.Source(request));
        return opening.OpenOnUiThreadAsync(host, restore);
    }

    private Task<NavigationResult> DispatchAsync() =>
        _session.Navigator.DispatchAsync(OpenOnUiThreadAsync, _cancellationToken,
            changesSection: Options?.Section is not null);

    private Task<NavigationResult> OpenOnUiThreadAsync(AppShell host) => OpenOnUiThreadAsync(host, null);

    private async Task<NavigationResult> OpenOnUiThreadAsync(AppShell host, Action<Page>? restore)
    {
        // Resolving an application mapping can race a region moving to a different window.
        if (_session.Region is { } local && _page.Destination is Registration.AppShellPageMapping mapping &&
            !local.Region.Owns(mapping))
        {
            return NavigationResult.HostUnavailable;
        }

        using var reservation = Options?.Group?.Reserve(_session);
        if (reservation is { Accepted: false })
        {
            return NavigationResult.Rejected;
        }

        ShellSection? requestedSection = null;
        _previousSection = Options?.Section is not null ? host.SelectedSection : null;
        if (Options?.Section is { } sectionId)
        {
            if (_session.Region is not null ||
                !SectionNavigation.TryFindSection(host, sectionId, out var index, out requestedSection) ||
                host.ItemsView[index] is not { } item)
            {
                return NavigationResult.UnknownSection;
            }

            // A lookup can still pop to an existing page without creating another resource.
            if (_session.Pages.IsReleaseQueueFull && FindReusable(requestedSection) is null)
            {
                return NavigationResult.QueueFull;
            }

            var selection = await _session.Navigator.Sections.SelectItemAsync(host, item, _cancellationToken);
            if (selection != NavigationResult.Completed)
            {
                return selection;
            }
        }

        if (_session.CurrentStack is not { } section)
        {
            return NavigationResult.UnknownSection;
        }

        if (requestedSection is not null && !ReferenceEquals(section, requestedSection))
        {
            return NavigationResult.Rejected;
        }

        var currentAttachment = _session.Attachment!;
        if (_session.Region is null && requestedSection is null &&
            section is ShellSection { RootPageRequest: not null } selected)
        {
            var ready = await _session.Navigator.Sections.WaitForSelectedRootAsync(host, selected, currentAttachment,
                _cancellationToken);
            if (ready != NavigationResult.Completed)
            {
                return ready;
            }
        }

        if (ResultNeedsRoot(section))
        {
            return NavigationResult.NoHistory;
        }

        if (_operation != PageOperation.Push && section.ModalStack.Count > 0 ||
            _operation == PageOperation.ReplaceStack && section.IsNavigating)
        {
            return NavigationResult.Rejected;
        }

        if (FindReusable(section) is { } existing)
        {
            if (section.ModalStack.Count == 0 && ReferenceEquals(section.CurrentPage, existing))
            {
                return FinishOpening(host, section);
            }

            if (Options?.Reuse == ShellPageReuse.PopToExisting)
            {
                var result = await _session.Navigator.PopToPageAsync(host, section, existing, _cancellationToken);
                return FinishOpening(host, section, result);
            }
        }

        return await CreateAndNavigateAsync(host, section, currentAttachment.Token, restore);
    }

    private Page? FindReusable(NavigationPage section) =>
        _bindPage is null && _operation == PageOperation.Push &&
        Options is { Key: { } key, Reuse: not ShellPageReuse.AlwaysPush } options
            ? PageStack.FindReusable(section, _session.Pages, _page, key, options.Reuse)
            : null;

    private bool ResultNeedsRoot(NavigationPage section) =>
        (_bindPage is not null || _operation == PageOperation.Replace) && section.StackDepth == 0;

    private NavigationResult FinishOpening(AppShell host, NavigationPage section,
        NavigationResult result = NavigationResult.Completed)
    {
        if (result == NavigationResult.Completed && _session.Region is { } region && Options?.ActivateRegion != false)
        {
            region.ActivateAfterOpen();
        }

        if (result == NavigationResult.Completed && section is ShellSection destination &&
            _previousSection is { } from &&
            !ReferenceEquals(from, section) && !_session.IsDisposed &&
            (_session.AttachedShell is null || ReferenceEquals(host, _session.AttachedShell)))
        {
            _session.Navigator.Sections.UpdatePreviousSection(host, destination, from,
                Options?.ReturnToPreviousSectionOnBack == true);
        }

        return result;
    }

    private async Task<NavigationResult> CreateAndNavigateAsync(AppShell host, NavigationPage section,
        CancellationToken attachment, Action<Page>? restore)
    {
        if (_session.Pages.IsReleaseQueueFull)
        {
            return NavigationResult.QueueFull;
        }

        var group = Options?.Group;
        if (group is not null && !group.TryJoin(_session))
        {
            return NavigationResult.Rejected;
        }

        var windowLifetime = _session.WindowToken;
        using var linkedLifetime = _cancellationToken.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(attachment, _cancellationToken)
            : null;
        var lifetime = linkedLifetime?.Token ?? attachment;
        ShellPageContent? content = null;
        Page? target = null;
        var tracked = false;
        Page? origin = null;
        var pendingCreation = _page.IsDeferred
            ? new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)
            : null;
        var replacement = _operation == PageOperation.ReplaceStack
            ? new StackReplacement(section, _session, lifetime)
            : null;
        if (pendingCreation is not null)
        {
            _session.TrackPendingCreation(pendingCreation.Task);
        }

        bool HasCommittedResultPage() =>
            _bindPage is not null && target is not null && section.HasStackPage(target);

        Task CancelIfDetached(NavigatingFromEventArgs args)
        {
            if (lifetime.IsCancellationRequested || !ReferenceEquals(_session.CurrentStack, section) ||
                (tracked && !_session.Pages.IsTracked(target!)) || ResultNeedsRoot(section) ||
                content?.Content is Page suppliedPage && !section.HasStackPage(suppliedPage) &&
                PageStack.IsPageOwned(host, suppliedPage))
            {
                args.Cancel = true;
            }

            return Task.CompletedTask;
        }

        try
        {
            if (!_page.TryClaimLifetime())
            {
                return NavigationResult.Rejected;
            }

            content = await _page.CreateAsync(lifetime);
            if (_source == PageSource.MappingFactory && content.Content is Page createdPage)
            {
                if (PageStack.IsPageOwned(host, createdPage))
                {
                    return NavigationResult.Rejected;
                }

                if (PageLifetimes.GetFactoryPageLifetime(createdPage, content.Lifetime) is { } pageLifetime)
                {
                    content = content with { Lifetime = pageLifetime };
                }
            }

            if (attachment.IsCancellationRequested)
            {
                return NavigationResult.HostUnavailable;
            }

            _cancellationToken.ThrowIfCancellationRequested();
            if (_session.Region?.ParentNavigating == true || !ReferenceEquals(section, _session.CurrentStack) ||
                replacement is not null && (section.IsNavigating || !replacement.IsUnchanged()))
            {
                return NavigationResult.Rejected;
            }

            if (ResultNeedsRoot(section))
            {
                return NavigationResult.NoHistory;
            }

            ArgumentNullException.ThrowIfNull(content);
            if (content.Content is PageAdmissionFailure failure)
            {
                return failure.Result;
            }

            ShellPageRequest.ValidateContent(content.Content);
            target = content.Content as Page ??
                     new ContentPage { Content = content.Content, Header = content.Title };
            if (content.Content is not Page || !section.HasStackPage(target))
            {
                if (content.Content is Page suppliedPage && PageStack.IsPageOwned(host, suppliedPage))
                {
                    return NavigationResult.Rejected;
                }

                _session.RememberPage(target, content, Options, section.StackDepth == 0 ||
                                                                _operation == PageOperation.ReplaceStack ||
                                                                _operation == PageOperation.Replace &&
                                                                section.StackDepth == 1);
                restore?.Invoke(target);
                var onRemoved = _bindPage?.Invoke(section, target);
                tracked = _session.Pages.Track(section, target, content, windowLifetime, onRemoved,
                    removeOnSectionRemoval: group is not null ||
                                            _source != PageSource.Request && content.Lifetime is not null,
                    options: Options, destination: _page.Destination);
            }
            else if (_bindPage is not null || _operation != PageOperation.Push || group is not null)
            {
                return NavigationResult.Rejected;
            }
            else if (_source == PageSource.Di)
            {
                return ReferenceEquals(NavigationContext.ActivePageOf(section), target)
                    ? FinishOpening(host, section)
                    : NavigationResult.Rejected;
            }

            pendingCreation?.TrySetResult();
            origin = section.CurrentPage;
            if (origin is not null)
            {
                replacement?.Attach(origin, target);
                origin.Navigating += CancelIfDetached;
            }

            var navigation = NavigateAsync(section, target, lifetime, attachment, restore is not null);
            var result = replacement is null ? await navigation : await replacement.FinishAsync(navigation, target);
            return FinishOpening(host, section, result);
        }
        catch (OperationCanceledException) when (attachment.IsCancellationRequested &&
                                                 (replacement is null || target is null ||
                                                  !section.HasStackPage(target)))
        {
            return HasCommittedResultPage() ? FinishOpening(host, section) : NavigationResult.HostUnavailable;
        }
        finally
        {
            try
            {
                if (origin is not null)
                {
                    origin.Navigating -= CancelIfDetached;
                    replacement?.Detach(origin);
                }

                if (!tracked)
                {
                    var order = (object?)group ?? section;
                    _session.Pages.Discard(content?.Lifetime, order);
                    _session.Pages.Discard(group?.Leave(), order);
                }
                else if (target is not null && !section.HasStackPage(target))
                {
                    _session.Pages.Release(target);
                }
                else
                {
                    group?.MarkOpened();
                }
            }
            finally
            {
                pendingCreation?.TrySetResult();
            }
        }
    }

    private async Task<NavigationResult> NavigateAsync(NavigationPage section, Page target,
        CancellationToken lifetime, CancellationToken attachment, bool restoring)
    {
        using var guardCancellation = PageLeaveGuard.ObserveCancellation(_session.Pages, section.CurrentPage, lifetime);
        _session.EventTracker?.Target(section, target);
        if (_operation != PageOperation.Push && section.ModalStack.Count > 0)
        {
            return NavigationResult.Rejected;
        }

        await PageStack.ApplyAsync(section, target, _operation, restoring ? _silent : Options?.Transitions);

        // The native stack is updated before its transition finishes. Keep an already-open result page on reattach.
        if (attachment.IsCancellationRequested && (_bindPage is null || !section.HasStackPage(target)))
        {
            return NavigationResult.HostUnavailable;
        }

        if (!section.HasStackPage(target))
        {
            _cancellationToken.ThrowIfCancellationRequested();
            return NavigationResult.Rejected;
        }

        return NavigationResult.Completed;
    }
}
