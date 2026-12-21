namespace AppShell.Avalonia.Navigation.Sections;

using System.Diagnostics.CodeAnalysis;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class SectionNavigation
{
    private readonly NavigationContext _session;

    internal SectionNavigation(NavigationContext session)
    {
        _session = session;
    }

    internal bool IsCommittingSelection { get; private set; }

    internal async Task<NavigationResult> SelectItemAsync(AppShell host, object item,
        CancellationToken cancellationToken,
        bool reselect = false, bool isBack = false)
    {
        if (host.IndexOfSectionItem(item) < 0 || host.ResolveSection(item) is not { } target)
        {
            return NavigationResult.UnknownSection;
        }

        var attachment = _session.Attachment!;
        if (target.Group is not null && !target.IsAvailable)
        {
            return NavigationResult.Rejected;
        }

        if (ReferenceEquals(host.SelectedSection, target))
        {
            var ready = await WaitForSelectedRootAsync(host, target, attachment, cancellationToken);
            return ready == NavigationResult.Completed && reselect && ReferenceEquals(host.SelectedSection, target) &&
                   target.IsAvailable
                ? await ReselectAsync(host, target, cancellationToken)
                : ready;
        }

        if (!target.IsAvailable)
        {
            return NavigationResult.Rejected;
        }

        var origin = host.SelectedSection;
        var originPage = NavigationContext.ActivePageOf(origin);
        if (originPage is not null && PageLeaveGuard.IsWaiting(originPage))
        {
            return NavigationResult.Rejected;
        }

        var attachmentToken = attachment.Token;
        if (originPage is not null && _session.Pages.FindLeaveCallback(originPage) is { } guard)
        {
            using var lifetime = cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(attachmentToken, cancellationToken)
                : null;
            var args = new NavigatingFromEventArgs(target.StackTop, NavigationType.Replace);
            await guard.CheckAsync(args, lifetime?.Token ?? attachmentToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (attachmentToken.IsCancellationRequested)
            {
                return NavigationResult.HostUnavailable;
            }

            if (args.Cancel)
            {
                return NavigationResult.Rejected;
            }
        }

        var status = CheckSelection();
        if (status != NavigationResult.Completed)
        {
            return status;
        }

        if (originPage is not null && AppShell.GetCanLeaveCommand(originPage) is not null)
        {
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(attachmentToken, cancellationToken);
            var allowed = await PageLeaveGuard.CanLeaveAsync(originPage, lifetime.Token);
            status = CheckSelection();
            if (status != NavigationResult.Completed)
            {
                return status;
            }

            if (!allowed)
            {
                return NavigationResult.Rejected;
            }
        }

        if (!isBack && _session.Pages.IsReleaseQueueFull && target.NeedsRoot)
        {
            return NavigationResult.QueueFull;
        }

        IsCommittingSelection = true;
        try
        {
            host.CommitSelection(item);
        }
        finally
        {
            IsCommittingSelection = false;
        }

        return ReferenceEquals(host.SelectedSection, target)
            ? await WaitForSelectedRootAsync(host, target, attachment, cancellationToken, isBack)
            : NavigationResult.Rejected;

        NavigationResult CheckSelection()
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!ReferenceEquals(_session.AttachedShell, host) || !ReferenceEquals(_session.Attachment, attachment))
            {
                return NavigationResult.HostUnavailable;
            }

            return ReferenceEquals(host.SelectedSection, origin) &&
                   ReferenceEquals(NavigationContext.ActivePageOf(origin), originPage) &&
                   host.IndexOfSectionItem(item) >= 0 && target.IsAvailable
                ? NavigationResult.Completed
                : NavigationResult.Rejected;
        }
    }

    internal async Task<NavigationResult> WaitForSelectedRootAsync(AppShell host, ShellSection section,
        NavigationAttachment attachment, CancellationToken cancellationToken, bool isBack = false)
    {
        var result = section.RootPageRequest is null
            ? NavigationResult.Completed
            : await _session.Roots.EnsureSectionRootAsync(section, isBack).WaitAsync(cancellationToken);
        if (!ReferenceEquals(_session.AttachedShell, host) || !ReferenceEquals(_session.Attachment, attachment))
        {
            return NavigationResult.HostUnavailable;
        }

        return result == NavigationResult.Completed && !ReferenceEquals(host.SelectedSection, section)
            ? NavigationResult.Rejected
            : result;
    }

    private async Task<NavigationResult> ReselectAsync(AppShell host, ShellSection section,
        CancellationToken cancellationToken)
    {
        if (section.ResetOnReselect && (section.ModalStack.Count > 0 || section.CanGoBack))
        {
            var result = await ResetSectionAsync(host, section, cancellationToken);
            if (result == NavigationResult.Completed)
            {
                _session.EventTracker?.Reselected(section);
            }

            return result;
        }

        var parameter = section.ReselectCommandParameter;
        if (section.ReselectCommand is { } command && command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }

        _session.EventTracker?.Reselected(section);
        return NavigationResult.Completed;
    }

    internal async Task<NavigationResult> ResetSectionAsync(AppShell host, ShellSection target,
        CancellationToken cancellationToken)
    {
        var attachment = _session.Attachment!;
        var attachmentToken = attachment.Token;
        var modalOnly = target.ModalStack.Count > 0 && target.StackDepth <= 1;
        while (target.ModalStack.Count > 0)
        {
            using var modalCancellation = PageLeaveGuard.ObserveCancellation(_session.Pages,
                target.ModalStack.LastOrDefault(), cancellationToken, attachmentToken, checkBeforePop: true);
            if (await target.PopModalAsync() is null)
            {
                if (modalCancellation is not null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (attachmentToken.IsCancellationRequested)
                    {
                        return NavigationResult.HostUnavailable;
                    }
                }

                return NavigationResult.Rejected;
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (!ReferenceEquals(_session.Attachment, attachment))
            {
                return NavigationResult.HostUnavailable;
            }

            if (!host.NavigationItems.Any(item => ReferenceEquals(item.Section, target)))
            {
                return NavigationResult.UnknownSection;
            }
        }

        using var guardCancellation =
            PageLeaveGuard.ObserveCancellation(_session.Pages, target.CurrentPage, cancellationToken, attachmentToken,
                checkBeforePop: true);
        using var range = PageRemovalGuard.Observe(_session, target, null, cancellationToken);
        if (_session.Pages.GetOptions(target.CurrentPage)?.Transitions is { } transitions)
        {
            await target.PopToRootAsync(transitions.Back);
        }
        else
        {
            await target.PopToRootAsync();
        }

        if (target.ModalStack.Count == 0 && target.NavigationStack.Count <= 1)
        {
            _session.ClearForward(target);
            if (modalOnly)
            {
                _session.EventTracker?.Reset(target);
            }

            return NavigationResult.Completed;
        }

        if (guardCancellation is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attachmentToken.IsCancellationRequested)
            {
                return NavigationResult.HostUnavailable;
            }
        }

        return NavigationResult.Rejected;
    }

    internal static bool TryFindSection(AppShell host, ShellSectionId id, out int index,
        [NotNullWhen(true)] out ShellSection? section)
    {
        index = -1;
        section = null;
        if (string.IsNullOrEmpty(id.Value))
        {
            return false;
        }

        var position = 0;
        foreach (var item in host.ItemsView)
        {
            if (host.ResolveSection(item) is { } candidate &&
                string.Equals(candidate.Id, id.Value, StringComparison.Ordinal))
            {
                if (section is not null)
                {
                    return false;
                }

                index = position;
                section = candidate;
            }

            position++;
        }

        return section is not null;
    }

    private Dictionary<ShellSection, ShellSection>? _previousSections;

    internal bool HasPreviousSections => _previousSections is { Count: > 0 };

    internal bool CanReturnToPreviousSection(AppShell host, ShellSection section) =>
        FindPreviousSection(host, section) is not null;

    internal void ClearPreviousSections() => _previousSections = null;

    internal void ReconcilePreviousSections(IReadOnlyList<ShellNavigationItem> items)
    {
        if (_previousSections is not { } previousSections)
        {
            return;
        }

        foreach (var (section, previous) in previousSections)
        {
            if (FindSectionItem(items, section) is null || FindSectionItem(items, previous) is null)
            {
                previousSections.Remove(section);
            }
        }

        if (previousSections.Count == 0)
        {
            _previousSections = null;
        }
    }

    internal void UpdatePreviousSection(AppShell host, ShellSection section, ShellSection previous, bool enabled)
    {
        if (enabled && FindSectionItem(host.NavigationItems, previous) is not null &&
            FindSectionItem(host.NavigationItems, section) is not null)
        {
            (_previousSections ??= new(ReferenceEqualityComparer.Instance))[section] = previous;
        }
        else
        {
            _previousSections?.Remove(section);
        }
    }

    internal async Task<NavigationResult> ReturnToPreviousSectionAsync(AppShell host, ShellSection section,
        CancellationToken cancellationToken)
    {
        if (FindPreviousSection(host, section) is not { } item)
        {
            return NavigationResult.NoHistory;
        }

        var result = await SelectItemAsync(host, item.Item, cancellationToken, isBack: true);
        if (result == NavigationResult.Completed)
        {
            _previousSections?.Remove(section);
        }

        return result;
    }

    private ShellNavigationItem? FindPreviousSection(AppShell host, ShellSection section)
    {
        if (section.StackDepth != 1)
        {
            return null;
        }

        if (_previousSections?.TryGetValue(section, out var previous) == true &&
            previous.IsAvailable && FindSectionItem(host.NavigationItems, previous) is { } item)
        {
            return item;
        }

        return section.BackTarget is { } target && !ReferenceEquals(target, section) &&
               target.IsAvailable
            ? FindSectionItem(host.NavigationItems, target)
            : null;
    }

    private static ShellNavigationItem? FindSectionItem(IReadOnlyList<ShellNavigationItem> items,
        ShellSection section)
    {
        foreach (var item in items)
        {
            if (ReferenceEquals(item.Section, section))
            {
                return item;
            }
        }

        return null;
    }
}
