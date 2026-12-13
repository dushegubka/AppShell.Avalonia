namespace AppShell.Avalonia.Navigation.Events.Delivery;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

/// <summary>Use the actual native events. Replace has no event of its own in NavigationPage.</summary>
internal sealed class SectionTracker : IDisposable
{
    private readonly ShellSection _section;
    private readonly NavigationEventSource _events;
    private readonly DestinationCatalog _pages;
    private Page? _previous;
    private IReadOnlyList<Page>? _modalStack;
    private IReadOnlyList<Page>? _beforeBulkPop;
    private int _reportedPops;
    private int _depth;
    private bool _notified;

    internal SectionTracker(ShellSection section, NavigationEventSource events, DestinationCatalog pages)
    {
        _section = section;
        _events = events;
        _pages = pages;
        section.PropertyChanged += OnNavigatingChanged;
        RefreshSubscriptions();
        if (section.IsNavigating)
        {
            Capture();
        }
    }

    internal void RefreshSubscriptions()
    {
        RemoveHandlers();
        if (_events.Wants<PagePushed>())
        {
            _section.Pushed += OnPush;
        }

        if (_events.Wants<PagePopped>())
        {
            _section.Popped += OnPop;
        }

        if (_events.Wants<PageRemoved>())
        {
            _section.PageRemoved += OnRemoved;
            _section.PageInserted += OnInserted;
        }

        if (_events.Wants<ModalPagePushed>())
        {
            _section.ModalPushed += OnModalPush;
        }

        if (_events.Wants<ModalPagePopped>())
        {
            _section.ModalPopped += OnModalPop;
        }

        if (_events.Wants<SectionReset>())
        {
            _section.PoppedToRoot += OnReset;
        }
    }

    private void Capture()
    {
        _notified = false;
        _depth = _section.StackDepth;
        _reportedPops = 0;
        // Avalonia removes the entire range before calling NavigatedFrom on each page.
        // Retain its existing read-only view only when more than one pop is possible.
        _beforeBulkPop = _depth > 2 && _events.Wants<PagePopped>() ? _section.NavigationStack : null;
        _previous = _section.CurrentPage;
        _modalStack = _events.Wants<ModalPagePushed>() || _events.Wants<ModalPagePopped>()
            ? _section.ModalStack
            : null;
    }

    private void OnNavigatingChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == NavigationPage.ContentProperty && _section.Content is Page entering)
        {
            _pages.ClearReleasedKey(entering);
        }

        if (args.Property != NavigationPage.IsNavigatingProperty)
        {
            return;
        }

        if (_section.IsNavigating)
        {
            Capture();
            return;
        }

        var previous = _previous;
        _previous = null;
        var before = _beforeBulkPop;
        _beforeBulkPop = null;
        if (before is not null && _section.StackDepth < before.Count && _section.CurrentPage is { } destination)
        {
            var depth = _section.StackDepth;
            for (var index = before.Count - _reportedPops - 1; index >= depth; index--)
            {
                PublishPop(before[index], destination);
            }

            _modalStack = null;
            return;
        }

        var modals = _modalStack;
        _modalStack = null;
        if (!_notified && modals is not null)
        {
            var after = _section.ModalStack;
            if (after.Count > modals.Count)
            {
                PublishModalPush(after[^1]);
            }
            else if (after.Count < modals.Count)
            {
                for (var index = modals.Count - 1; index >= after.Count; index--)
                {
                    PublishModalPop(modals[index]);
                }
            }
        }

        if (_notified || _section.CurrentPage is not { } current || ReferenceEquals(previous, current))
        {
            return;
        }

        // A throwing NavigatedTo/From can prevent the native notification after a committed mutation.
        if (_section.StackDepth > _depth)
        {
            PublishPush(previous, current);
        }
        else if (previous is not null && _section.StackDepth < _depth)
        {
            PublishPop(previous, current);
        }
        else if (previous is not null && _events.Wants<PageReplaced>())
        {
            _events.Publish(new PageReplaced(_pages.Describe(_section, previous, removed: true),
                _pages.Describe(_section, current)));
        }
    }

    private void OnPush(object? sender, NavigationEventArgs args)
    {
        _notified = true;
        PublishPush(_previous, args.Page);
    }

    private void PublishPush(Page? previous, Page current)
    {
        if (!_events.Wants<PagePushed>())
        {
            return;
        }

        if (ReferenceEquals(previous, current))
        {
            var stack = _section.NavigationStack;
            previous = stack.Count > 1 ? stack[^2] : null;
        }

        _events.Publish(new PagePushed(previous is null ? null : _pages.Describe(_section, previous),
            _pages.Describe(_section, current)));
    }

    private void OnPop(object? sender, NavigationEventArgs args)
    {
        _notified = true;
        _reportedPops++;
        if (_section.CurrentPage is { } current)
        {
            PublishPop(args.Page, current);
        }
    }

    private void PublishPop(Page removed, Page current)
    {
        if (_events.Wants<PagePopped>())
        {
            _events.Publish(new PagePopped(_pages.Describe(_section, removed, removed: true),
                _pages.Describe(_section, current)));
        }
    }

    private void OnModalPush(object? sender, ModalPushedEventArgs args)
    {
        _notified = true;
        PublishModalPush(args.Modal);
    }

    private void PublishModalPush(Page modal)
    {
        if (_events.Wants<ModalPagePushed>())
        {
            var stack = _section.ModalStack;
            var previous = stack.Count > 1 ? _pages.Describe(_section, stack[^2], true)
                : _section.CurrentPage is { } page ? _pages.Describe(_section, page) : (PageDestination?)null;
            _events.Publish(new ModalPagePushed(previous, _pages.Describe(_section, modal, true)));
        }
    }

    private void OnModalPop(object? sender, ModalPoppedEventArgs args)
    {
        _notified = true;
        PublishModalPop(args.Modal);
    }

    private void PublishModalPop(Page modal)
    {
        if (_events.Wants<ModalPagePopped>())
        {
            _events.Publish(new ModalPagePopped(_pages.Describe(_section, modal, true, true),
                _pages.Current(_section)));
        }
    }

    private void OnInserted(object? sender, PageInsertedEventArgs args) => _pages.ClearReleasedKey(args.Page);

    private void OnRemoved(object? sender, PageRemovedEventArgs args)
    {
        if (_events.Wants<PageRemoved>())
        {
            _events.Publish(new PageRemoved(_pages.Describe(_section, args.Page, removed: true)));
        }
    }

    private void OnReset(object? sender, NavigationEventArgs args)
    {
        if (_events.Wants<SectionReset>())
        {
            _events.Publish(new SectionReset(DestinationCatalog.Id(_section)));
        }
    }

    public void Dispose()
    {
        _section.PropertyChanged -= OnNavigatingChanged;
        RemoveHandlers();
        _previous = null;
        _beforeBulkPop = null;
        _modalStack = null;
    }

    private void RemoveHandlers()
    {
        _section.Pushed -= OnPush;
        _section.Popped -= OnPop;
        _section.ModalPushed -= OnModalPush;
        _section.ModalPopped -= OnModalPop;
        _section.PageRemoved -= OnRemoved;
        _section.PageInserted -= OnInserted;
        _section.PoppedToRoot -= OnReset;
    }
}
