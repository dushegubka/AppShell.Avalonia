namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class SectionSelection
{
    private const string InvalidSectionTemplate = "SectionTemplate must build a ShellSection.";
    private readonly Dictionary<object, ShellSection> _sections = new(new SectionItemComparer());
    internal object? CommittedItem { get; private set; }
    private object? _pendingActiveItem;
    private bool _acceptingSelection;
    private bool _restoringSelection;
    internal bool UpdatingItemsSource;

    private readonly AppShell _shell;

    internal SectionSelection(AppShell shell)
    {
        _shell = shell;
    }

    internal void ClearPendingItem() => _pendingActiveItem = null;

    internal void RequestActiveItem(object? value)
    {
        _pendingActiveItem = _sections.Comparer.Equals(CommittedItem, value) ? null : value;
        ApplyPendingActiveItem();
    }

    internal void PrepareInitialSelection()
    {
        // TabControl may not have realized its disabled containers when the session starts loading roots.
        if (ResolveSection(_shell.SelectedItem) is not { Group: not null, IsAvailable: false })
        {
            _shell.UpdateSelectedSection();
            return;
        }

        foreach (var entry in _shell.NavigationItems)
        {
            if (entry.Section.IsAvailable)
            {
                CommitSelection(entry.Item);
                return;
            }
        }

        PublishActiveItem(null);
        _shell.UpdateSelectedSection(null);
    }

    internal void OnSelectedItemChanged()
    {
        if (_restoringSelection || UpdatingItemsSource)
        {
            return;
        }

        var requested = _shell.SelectedItem;
        if (!_acceptingSelection && requested is not null && CommittedItem is { } previous &&
            IndexOfSectionItem(previous) >= 0 && _shell.AttachedSession is { } session &&
            !_sections.Comparer.Equals(requested, previous) &&
            (RequiresNavigation(session, requested) ||
             _shell.HasGroups && ResolveSection(requested) is { Group: not null, IsAvailable: false }))
        {
            Dispatcher.UIThread.Post(() => RestoreAndRequestSelection(session, previous, requested),
                DispatcherPriority.Send);
            return;
        }

        PublishActiveItem(requested);
        _shell.UpdateSelectedSection();
    }

    private void RestoreAndRequestSelection(NavigationContext session, object previous, object requested)
    {
        if (!ReferenceEquals(_shell.AttachedSession, session) ||
            !_sections.Comparer.Equals(_shell.SelectedItem, requested))
        {
            return;
        }

        var previousIndex = IndexOfSectionItem(previous);
        if (previousIndex < 0)
        {
            PublishActiveItem(_shell.SelectedItem);
            _shell.UpdateSelectedSection();
            return;
        }

        _restoringSelection = true;
        try
        {
            _shell.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, previousIndex);
        }
        finally
        {
            _restoringSelection = false;
        }

        _ = RequestSelectionAsync(session, requested);
    }

    internal void CommitSelection(object item)
    {
        var index = IndexOfSectionItem(item);
        if (index < 0)
        {
            return;
        }

        _pendingActiveItem = null;
        _acceptingSelection = true;
        try
        {
            _shell.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
        }
        finally
        {
            _acceptingSelection = false;
        }

        // SelectedItem normally notified us synchronously. Equal-valued models can
        // change the selected instance without raising that property notification.
        if (!_sections.Comparer.Equals(CommittedItem, _shell.SelectedItem))
        {
            PublishActiveItem(_shell.SelectedItem);
            _shell.UpdateSelectedSection();
        }
    }

    private void PublishActiveItem(object? item)
    {
        var previous = CommittedItem;
        if (!_sections.Comparer.Equals(previous, item))
        {
            CommittedItem = item;
            _shell.NotifyActiveItemChanged(previous, item);
        }
    }

    internal async Task RequestSelectionAsync(NavigationContext session, object item, bool reselect = false,
        Control? anchor = null)
    {
        try
        {
            var result = await session.SelectItemAsync(item, reselect);
            // Reselecting a section leaves SelectedSection unchanged. A denied reset keeps its menu open.
            if (result == NavigationResult.Completed && anchor?.IsAttachedToVisualTree() == true &&
                ReferenceEquals(_shell.AttachedSession, session))
            {
                _shell.Menu.DismissSectionMenus();
            }
        }
        catch (Exception exception)
        {
            _shell.ReportNavigationFailure(exception);
        }
    }

    internal void SelectRequestedItem(object item, bool reselect = false)
    {
        if (ResolveSection(item) is not { } target || !target.IsAvailable)
        {
            return;
        }

        if (reselect && ReferenceEquals(target, _shell.SelectedSection) &&
            !target.HasReselectAction && !target.NeedsRoot && _shell.AttachedSession is { } current &&
            !current.HasSectionGuard(target))
        {
            CommitSelection(item);
            current.EventTracker?.Reselected(target);
            return;
        }

        if (_shell.AttachedSession is { } session &&
            (RequiresNavigation(session, item) || reselect &&
                ReferenceEquals(target, _shell.SelectedSection) &&
                (target.HasReselectAction || target.NeedsRoot)))
        {
            _ = RequestSelectionAsync(session, item, reselect);
        }
        else
        {
            CommitSelection(item);
        }
    }

    internal bool RequiresNavigation(NavigationContext session, object item) =>
        session.HasSectionGuard(_shell.SelectedSection) ||
        session.Pages.IsReleaseQueueFull && ResolveSection(item) is { NeedsRoot: true };

    internal void OnItemsChanged()
    {
        if (UpdatingItemsSource)
        {
            return;
        }

        RefreshSectionItems();
        var index = IndexOfSectionItem(CommittedItem);
        _shell.UpdateSelectedSection(index >= 0 ? _shell.ItemsView[index] : _shell.SelectedItem);
        ApplyPendingActiveItem();
    }

    internal void RefreshSectionItems()
    {
        if (_sections.Count > 0)
        {
            var retained = _shell.ItemsView.OfType<object>().ToHashSet(_sections.Comparer);
            foreach (var item in _sections.Keys.Where(item => !retained.Contains(item)).ToArray())
            {
                _sections.Remove(item);
            }
        }

        _shell.RefreshNavigationItems();
    }

    internal void OnLostSelection(object? sender, EventArgs e)
    {
        // A collection change can drop the native index before it finishes updating the selection.
        if (!UpdatingItemsSource && _shell.SelectedIndex < 0)
        {
            RestoreRetainedSelection();
        }
    }

    internal void RestoreRetainedSelection(bool usePendingItem = false)
    {
        var index = IndexOfSectionItem(CommittedItem);
        if (index < 0 && usePendingItem)
        {
            var pendingIndex = IndexOfSectionItem(_pendingActiveItem);
            if (pendingIndex >= 0 && ResolveSection(_shell.ItemsView[pendingIndex]) is { } section &&
                section.IsAvailable)
            {
                index = pendingIndex;
                _pendingActiveItem = null;
            }
        }

        if (index >= 0 && index != _shell.SelectedIndex)
        {
            _shell.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
        }
    }

    internal int IndexOfSectionItem(object? item)
    {
        if (item is not null)
        {
            for (var index = 0; index < _shell.ItemsView.Count; index++)
            {
                if (_sections.Comparer.Equals(_shell.ItemsView[index], item))
                {
                    return index;
                }
            }
        }

        return -1;
    }

    internal void ApplyPendingActiveItem()
    {
        if (UpdatingItemsSource || _pendingActiveItem is not { } item ||
            IndexOfSectionItem(item) < 0 || ResolveSection(item) is null)
        {
            return;
        }

        _pendingActiveItem = null;
        SelectRequestedItem(item);
    }

    internal ShellSection? ResolveSection(object? item)
    {
        if (item is ShellSection section)
        {
            return section;
        }

        if (item is null)
        {
            return null;
        }

        if (_sections.TryGetValue(item, out var cached))
        {
            return cached;
        }

        if (_shell.SectionTemplate is not { } template || !template.Match(item))
        {
            return null;
        }

        var created = template.Build(item) as ShellSection ??
                      throw new InvalidOperationException(InvalidSectionTemplate);
        created.DataContext = item;
        _sections.Add(item, created);
        return created;
    }
}
