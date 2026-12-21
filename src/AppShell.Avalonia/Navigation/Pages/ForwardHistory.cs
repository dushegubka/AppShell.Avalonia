namespace AppShell.Avalonia.Navigation.Pages;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Controls;
using Contracts;
using Session;
using State;

/// <summary>Retain only reopening data. A native stack snapshot lives for the duration of a transition.</summary>
internal sealed class ForwardHistory
{
    private readonly NavigationContext _session;
    private readonly List<PageReplay> _entries = [];
    private IReadOnlyList<Page>? _before;
    private PageReplay? _opening;
    private int _limit;

    internal ForwardHistory(NavigationContext session)
    {
        _session = session;
    }

    // Stay subscribed while another tab is selected. Native navigation on a hidden stack
    // must invalidate that stack's forward branch as well.
    internal void Connect(NavigationPage stack)
    {
        stack.PropertyChanged += OnChanged;
        stack.PageRemoved += OnEdit;
        stack.PageInserted += OnEdit;
    }

    internal void Disconnect(NavigationPage stack)
    {
        stack.PropertyChanged -= OnChanged;
        stack.PageRemoved -= OnEdit;
        stack.PageInserted -= OnEdit;
        _before = null;
    }

    internal bool CanGoForward => _entries.Count != 0;

    internal void SetLimit(int limit)
    {
        _limit = limit;
        if (limit == 0)
        {
            _before = null;
        }

        if (_entries.Count > limit)
        {
            _entries.RemoveRange(0, _entries.Count - limit);
        }
    }

    internal void Clear() => _entries.Clear();

    private void OnChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (sender is not NavigationPage stack)
        {
            return;
        }

        if (change.Property == ShellSection.ForwardLimitProperty && stack is ShellSection section)
        {
            SetLimit(section.ForwardLimit);
        }
        else if (change.Property == NavigationPage.IsNavigatingProperty && _limit > 0)
        {
            var canForward = CanGoForward;
            TransitionChanged(stack, _session.Memory);
            PublishIfChanged(stack, canForward);
        }
    }

    private void PublishIfChanged(NavigationPage stack, bool previous)
    {
        if (previous != CanGoForward && _session.ObservedSection == stack &&
            _session.Navigator.Current.CanGoForward != CanGoForward)
        {
            _session.Publish();
        }
    }

    private void TransitionChanged(NavigationPage stack, PageMemory? memory)
    {
        if (stack.IsNavigating)
        {
            _before = stack.NavigationStack;
            return;
        }

        var before = _before;
        _before = null;
        if (before is null)
        {
            return;
        }

        var depth = stack.StackDepth;
        if (before.Count > depth && (depth == 0 || ReferenceEquals(before[depth - 1], stack.StackTop)))
        {
            // Bulk pops are reported after all removed entries have left the native stack.
            for (var i = before.Count - 1; i >= depth; i--)
            {
                Remember(memory?.Get(before[i]));
            }
        }
        else if (before.Count != depth || depth > 0 && !ReferenceEquals(before[^1], stack.StackTop))
        {
            if (_opening is not null && depth == before.Count + 1 &&
                ReferenceEquals(_entries.LastOrDefault(), _opening) && stack.StackTop is { } page &&
                ReferenceEquals(memory?.Get(page)?.Target, _opening.Target))
            {
                _entries.RemoveAt(_entries.Count - 1);
            }
            else
            {
                _entries.Clear();
            }
        }
    }

    private void OnEdit(object? sender, EventArgs args)
    {
        if (sender is not NavigationPage stack || stack.IsNavigating || _limit == 0)
        {
            return;
        }

        var previous = CanGoForward;
        if (args is PageRemovedEventArgs removed && stack.StackDepth == 0 && AppShell.GetClearRootOnBack(stack))
        {
            Remember(_session.Memory?.Get(removed.Page));
        }
        else
        {
            _entries.Clear();
        }

        PublishIfChanged(stack, previous);
    }

    private void Remember(PageReplay? page)
    {
        if (page is null)
        {
            // Forward cannot jump across a non-reproducible intermediate page.
            _entries.Clear();
            return;
        }

        if (_entries.Count == _limit)
        {
            _entries.RemoveAt(0);
        }

        _entries.Add(page);
    }

    internal async Task<NavigationResult> OpenAsync(NavigationContext context, AppShell host, CancellationToken token)
    {
        if (_entries.Count == 0)
        {
            return NavigationResult.NoHistory;
        }

        if (context.CurrentStack is not { IsNavigating: false, ModalStack.Count: 0 })
        {
            return NavigationResult.Rejected;
        }

        _opening = _entries[^1];
        try
        {
            return await PageOpening.ReplayAsync(context, host, _opening, PageOperation.Push,
                _opening.GetForwardOptions(),
                null, token);
        }
        finally
        {
            _opening = null;
        }
    }
}
