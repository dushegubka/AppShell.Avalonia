namespace AppShell.Avalonia.Navigation.State;

using global::Avalonia.Controls;
using Session;

internal static class StateCapture
{
    private const string MissingHost = "Capture requires an attached AppShell.";
    private const string Busy = "Capture requires idle navigation stacks.";
    private const string DuplicateKey = "The navigation state key '{0}' occurs more than once in its parent.";

    internal static Dictionary<string, PageImage[]> Read(NavigationContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var host = context.AttachedShell ?? throw new InvalidOperationException(MissingHost);
        var sections = new Dictionary<string, PageImage[]>(StringComparer.Ordinal);
        foreach (var item in host.NavigationItems)
        {
            if (item.Section is { Id: { } id } section && !string.IsNullOrWhiteSpace(id))
            {
                Add(sections, id, ReadStack(context, section, 0, token));
            }
        }

        return sections;
    }

    private static PageImage[] ReadStack(NavigationContext context, NavigationPage stack,
        int depth, CancellationToken token)
    {
        StateConversion.CheckDepth(depth);
        if (stack.IsNavigating || stack.NavigationStack.Count != stack.StackDepth)
        {
            throw new InvalidOperationException(Busy);
        }

        var images = new List<PageImage>();
        foreach (var page in stack.NavigationStack)
        {
            token.ThrowIfCancellationRequested();
            var replay = context.Memory?.Get(page);
            var persistence = replay?.Target.Persistence;
            if (persistence is null && (images.Count > 0 || context.Memory?.IsDynamic(page) == true))
            {
                // Skipping a parent must not attach its descendants to an unrelated page.
                break;
            }

            var state = persistence?.ViewModelState?.Capture(context.Memory!.GetViewModel(page));
            var children = ReadRegions(context, page, depth, token);
            images.Add(new PageImage(persistence is null ? null : replay, state, children));
        }

        return images.ToArray();
    }

    private static Dictionary<string, PageImage[]>? ReadRegions(NavigationContext context, Page page, int depth,
        CancellationToken token)
    {
        Dictionary<string, PageImage[]>? regions = null;
        if (context.Regions is { } collection)
        {
            foreach (var child in collection.Children)
            {
                if (child.Owner == page && child.Region.RestorationKey is { } key && child.Host is { } host)
                {
                    regions ??= new(StringComparer.Ordinal);
                    Add(regions, key, ReadStack(child.Region.Session, host, depth + 1, token));
                }
            }
        }

        return regions;
    }

    private static void Add(Dictionary<string, PageImage[]> stacks, string key, PageImage[] entries)
    {
        if (!stacks.TryAdd(key, entries))
        {
            throw new InvalidOperationException(string.Format(DuplicateKey, key));
        }
    }
}
