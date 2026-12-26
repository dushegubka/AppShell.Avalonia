namespace AppShell.Avalonia.Navigation.State;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using Contracts;
using Pages;
using Sections;
using Session;

/// <summary>Run under the window's navigation gate. Each child owns its own gate.</summary>
internal sealed class StateRestoration
{
    private readonly RestoreResult _outcome;

    internal StateRestoration(RestoreResult outcome)
    {
        _outcome = outcome;
    }

    internal async Task<NavigationResult> RestoreAsync(NavigationContext context, AppShell host,
        Dictionary<string, PageImage[]> sections, ShellSectionId? active, CancellationToken token)
    {
        _outcome.Locate(active);
        if (active is { } selected &&
            (string.IsNullOrWhiteSpace(selected.Value) || !sections.ContainsKey(selected.Value)))
        {
            return NavigationResult.UnknownSection;
        }

        var last = active?.Value ?? host.SelectedSection?.Id;

        bool NeedsRestore(KeyValuePair<string, PageImage[]> entry) =>
            entry.Key == last || HasHistory(entry.Value);

        // Removed, unused sections contain only a placeholder. Do not require or materialize them.
        var pending = sections.Where(NeedsRestore).OrderBy(entry => entry.Key == last).ToArray();
        foreach (var (key, _) in pending)
        {
            _outcome.Locate(new ShellSectionId(key));
            if (!SectionNavigation.TryFindSection(host, new ShellSectionId(key), out _, out var section))
            {
                return NavigationResult.UnknownSection;
            }

            if (section is not { IsAvailable: true, IsNavigating: false, StackDepth: <= 1, ModalStack.Count: 0 })
            {
                return NavigationResult.Rejected;
            }
        }

        // Do not materialize unused lazy roots. Visit the saved active section last.
        var initial = host.ActiveItem;
        var initialId = host.SelectedSection?.Id;
        foreach (var (key, stack) in pending)
        {
            _outcome.Locate(new ShellSectionId(key));
            token.ThrowIfCancellationRequested();
            if (!SectionNavigation.TryFindSection(host, new ShellSectionId(key), out var index, out var section) ||
                section is null || host.ItemsView[index] is not { } item)
            {
                return NavigationResult.UnknownSection;
            }

            var result = await SelectAsync(context, host, item, token);
            if (result != NavigationResult.Completed)
            {
                return result;
            }

            result = await RestoreStackAsync(context, host, section, stack, token);
            if (result != NavigationResult.Completed)
            {
                return result;
            }
        }

        if (active is null && initial is not null && !ReferenceEquals(initial, host.ActiveItem))
        {
            _outcome.Locate(initialId is null ? null : new ShellSectionId(initialId));
            return await SelectAsync(context, host, initial, token);
        }

        return NavigationResult.Completed;
    }

    private static bool HasHistory(PageImage[] stack)
    {
        if (stack.Length == 0)
        {
            return false;
        }

        if (stack.Length > 1 || stack[0].Replay is not null)
        {
            return true;
        }

        // A static root only anchors its child regions. Their keys alone are not history.
        if (stack[0].Regions is { } regions)
        {
            foreach (var (_, child) in regions)
            {
                if (HasHistory(child))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private async Task<NavigationResult> SelectAsync(NavigationContext context, AppShell host,
        object item, CancellationToken token)
    {
        var before = host.ActiveItem;
        try
        {
            return await context.Navigator.Sections.SelectItemAsync(host, item, token);
        }
        finally
        {
            _outcome.HasChanges |= !ReferenceEquals(before, host.ActiveItem);
        }
    }

    private async Task<NavigationResult> RestoreStackAsync(NavigationContext context, AppShell host,
        NavigationPage stack, PageImage[] pages, CancellationToken token)
    {
        if (context.CurrentStack != stack || stack.IsNavigating || stack.ModalStack.Count != 0 ||
            stack.StackDepth > 1 || context.Region is not null && stack.StackDepth == 1 &&
            pages is not [{ Replay: null }, ..])
        {
            return NavigationResult.Rejected;
        }

        var region = _outcome.FailedRegion;
        for (var index = 0; index < pages.Length; index++)
        {
            _outcome.Locate(_outcome.FailedSection, region, pages[index].Replay?.Target.Persistence?.Key);
            token.ThrowIfCancellationRequested();
            if (context.AttachedShell != host || context.CurrentStack != stack)
            {
                return NavigationResult.HostUnavailable;
            }

            var image = pages[index];
            if (image.Replay is { } replay)
            {
                var result = await OpenAsync(context, host, stack, replay, image.State, index == 0, token);
                if (result != NavigationResult.Completed)
                {
                    return result;
                }
            }

            if (stack.StackTop is not { } owner)
            {
                return NavigationResult.HostUnavailable;
            }

            if (image.Regions is { } regions)
            {
                var result = await RestoreRegionsAsync(context, host, owner, regions, token);
                if (result != NavigationResult.Completed)
                {
                    return result;
                }
            }
        }

        return NavigationResult.Completed;
    }

    private async Task<NavigationResult> OpenAsync(NavigationContext context, AppShell host, NavigationPage stack,
        PageReplay replay, object? state, bool root, CancellationToken token)
    {
        var before = stack.StackTop;
        var operation = root && stack.StackDepth > 0 ? PageOperation.ReplaceStack : PageOperation.Push;
        try
        {
            return await PageOpening.ReplayAsync(context, host, replay, operation, replay.ForwardOptions, page =>
            {
                if (replay.Target.Persistence?.ViewModelState is { } viewModelState)
                {
                    viewModelState.Restore(context.Memory!.GetViewModel(page), state);
                }
            }, token);
        }
        finally
        {
            // A navigation handler can throw after Avalonia has already committed the new top.
            _outcome.HasChanges |= !ReferenceEquals(before, stack.StackTop);
        }
    }

    private async Task<NavigationResult> RestoreRegionsAsync(NavigationContext context, AppShell host,
        Page owner, Dictionary<string, PageImage[]> regions, CancellationToken token)
    {
        host.UpdateLayout();
        foreach (var (key, pages) in regions)
        {
            _outcome.Locate(_outcome.FailedSection, key);
            token.ThrowIfCancellationRequested();
            var node = context.Regions?.Children.SingleOrDefault(child =>
                child.Owner == owner && child.Region.RestorationKey == key);
            if (node?.Host is not { } stack || !node.IsConnected)
            {
                return NavigationResult.HostUnavailable;
            }

            var child = node.Region.Session;
            var result = await child.Navigator.DispatchAsync(
                shell => RestoreStackAsync(child, shell, stack, pages, token), token);
            if (result != NavigationResult.Completed)
            {
                return result;
            }
        }

        return NavigationResult.Completed;
    }
}
