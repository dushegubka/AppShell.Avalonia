namespace AppShell.Avalonia.Navigation.Session;

using Sections;

/// <summary>Tracks nested calls by stack. Independent regions of a window have independent gates.</summary>
internal sealed class WindowWait : IDisposable
{
    // Only the check and the list mutation need to be atomic. Never run callbacks under this lock.
    private static readonly Lock _sync = new();
    private readonly NavigationCallback _caller;
    private readonly List<WindowWait> _requests;
    private readonly List<WindowWait> _target;

    private WindowWait(NavigationCallback caller, List<WindowWait> requests, List<WindowWait> target,
        bool acrossWindows)
    {
        _caller = caller;
        _requests = requests;
        _target = target;
        AcrossWindows = acrossWindows;
    }

    internal static bool TryBegin(NavigationContext destination, out WindowWait? wait, RootCreation? root = null)
    {
        wait = null;
        if (NavigationCallback.Current is not { Context: { } source } caller)
        {
            return true;
        }

        var creating = caller.IsRootFactory ? SectionRoots.CurrentCreation : null;
        if (ReferenceEquals(source, destination) && creating is null && root is null)
        {
            return true;
        }

        lock (_sync)
        {
            var requests = Dependencies(source, creating);
            var target = Dependencies(destination, root);
            if (ReferenceEquals(target, requests) || target.Count > 0 && Reaches(target, requests, []))
            {
                return false;
            }

            wait = new WindowWait(caller, requests, target,
                !ReferenceEquals(source.WindowSession, destination.WindowSession));
            requests.Add(wait);
            return true;
        }
    }

    private static List<WindowWait> Dependencies(NavigationContext context, RootCreation? root) =>
        root is null ? context.WindowWaits ??= [] : root.Waits ??= [];

    private static bool Reaches(List<WindowWait> requests, List<WindowWait> target, HashSet<List<WindowWait>> visited)
    {
        if (ReferenceEquals(requests, target))
        {
            return true;
        }

        if (visited.Add(requests))
        {
            foreach (var request in requests)
            {
                // A fire-and-forget call stops blocking its caller as soon as the callback returns.
                if (request._caller.Context is not null && Reaches(request._target, target, visited))
                {
                    return true;
                }
            }
        }

        return false;
    }

    internal bool AcrossWindows { get; }

    internal async Task<T> UntilAsync<T>(Task<T> task)
    {
        using (this)
        {
            return await task.ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _requests.Remove(this);
        }
    }
}
