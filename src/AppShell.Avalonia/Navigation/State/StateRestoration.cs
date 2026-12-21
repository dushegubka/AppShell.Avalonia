namespace AppShell.Avalonia.Navigation.State;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using Contracts;
using Pages;
using Sections;
using Session;

/// <summary>Run under the window's navigation gate. Each child owns its own gate.</summary>
internal static class StateRestoration
{
    internal static async Task<NavigationResult> RestoreAsync(NavigationContext context, AppShell host,
        Dictionary<string, PageImage[]> sections, ShellSectionId? active, CancellationToken token)
    {
        if (active is { } selected &&
            (string.IsNullOrWhiteSpace(selected.Value) || !sections.ContainsKey(selected.Value)))
        {
            return NavigationResult.UnknownSection;
        }

        foreach (var key in sections.Keys)
        {
            if (!SectionNavigation.TryFindSection(host, new ShellSectionId(key), out _, out var section))
            {
                return NavigationResult.UnknownSection;
            }

            if (section is not { IsNavigating: false, StackDepth: <= 1, ModalStack.Count: 0 })
            {
                return NavigationResult.Rejected;
            }
        }

        // Do not materialize unused lazy roots. Visit the saved active section last.
        var initial = host.SelectedItem;
        var last = active?.Value ?? host.SelectedSection?.Id;
        foreach (var (key, stack) in sections.OrderBy(entry => entry.Key == last))
        {
            token.ThrowIfCancellationRequested();
            if (key != last && (stack.Length == 0 || stack is [{ Replay: null, Regions: null }]))
            {
                continue;
            }

            if (!SectionNavigation.TryFindSection(host, new ShellSectionId(key), out var index, out var section) ||
                section is null || host.ItemsView[index] is not { } item)
            {
                return NavigationResult.UnknownSection;
            }

            var result = await context.Navigator.Sections.SelectItemAsync(host, item, token);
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

        if (active is null && initial is not null && !ReferenceEquals(initial, host.SelectedItem))
        {
            return await context.Navigator.Sections.SelectItemAsync(host, initial, token);
        }

        return NavigationResult.Completed;
    }

    private static async Task<NavigationResult> RestoreStackAsync(NavigationContext context, AppShell host,
        NavigationPage stack, PageImage[] pages, CancellationToken token)
    {
        if (context.CurrentStack != stack || stack.IsNavigating || stack.ModalStack.Count != 0 ||
            stack.StackDepth > 1 || context.Region is not null && stack.StackDepth == 1 &&
            pages is not [{ Replay: null }, ..])
        {
            return NavigationResult.Rejected;
        }

        for (var index = 0; index < pages.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            if (context.AttachedShell != host || context.CurrentStack != stack)
            {
                return NavigationResult.HostUnavailable;
            }

            var image = pages[index];
            if (image.Replay is { } replay)
            {
                var operation = index == 0 && stack.StackDepth > 0 ? PageOperation.ReplaceStack : PageOperation.Push;
                var result = await PageOpening.ReplayAsync(context, host, replay, operation, null, page =>
                {
                    if (replay.Target.Persistence?.Model is { } model)
                    {
                        model.Restore(context.Memory!.GetModel(page), image.State);
                    }
                }, token);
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

    private static async Task<NavigationResult> RestoreRegionsAsync(NavigationContext context, AppShell host,
        Page owner, Dictionary<string, PageImage[]> regions, CancellationToken token)
    {
        host.UpdateLayout();
        foreach (var (key, pages) in regions)
        {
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
