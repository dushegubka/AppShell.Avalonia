namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Session;

/// <summary>Supply the window to constructor injection during synchronous DI resolution.
/// A scoped INavigationEvents then retains the same source for that scope.</summary>
internal sealed class NavigationEventOwners
{
    private readonly Dictionary<IServiceProvider, AppShellSession> _opening = new(ReferenceEqualityComparer.Instance);

    internal AppShellSession? Find(IServiceProvider services)
    {
        lock (_opening)
        {
            return _opening.GetValueOrDefault(services);
        }
    }

    internal T Create<T>(IServiceProvider services, AppShellSession owner, Func<IServiceProvider, T> factory)
    {
        lock (_opening)
        {
            _opening.Add(services, owner);
        }

        try
        {
            return factory(services);
        }
        finally
        {
            lock (_opening)
            {
                _opening.Remove(services);
            }
        }
    }
}
