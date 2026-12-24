namespace AppShell.Avalonia.Navigation.State;

internal sealed class PagePersistence
{
    private const string IncompatibleViewModelState =
        "Page ViewModel '{0}' must implement '{1}' to restore this state.";

    private const string RestorationAlreadyConfigured = "The page target already has different restoration settings.";
    private const string TargetAlreadyUsed = "Configure restoration before using the page target.";

    private static readonly PagePersistence _usedWithoutRestoration = new();

    private PagePersistence()
    {
        Key = string.Empty;
    }

    internal PagePersistence(string key, int version, IViewModelState? viewModelState = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Key = key;
        Version = version;
        ViewModelState = viewModelState;
    }

    internal string Key { get; }
    internal int Version { get; }
    internal IViewModelState? ViewModelState { get; }

    internal static PagePersistence ForViewModel<TState>(Type viewModelType, string key, int version)
    {
        var contract = typeof(IRestorable<TState>);
        if (!contract.IsAssignableFrom(viewModelType))
        {
            throw new ArgumentException(string.Format(IncompatibleViewModelState, viewModelType, contract));
        }

        return new PagePersistence(key, version, new ViewModelState<TState>());
    }

    internal static void Configure(ref PagePersistence? slot, PagePersistence settings)
    {
        var current = Interlocked.CompareExchange(ref slot, settings, null);
        if (ReferenceEquals(current, _usedWithoutRestoration))
        {
            throw new InvalidOperationException(TargetAlreadyUsed);
        }

        if (current is not null &&
            (current.Version != settings.Version || current.Key != settings.Key ||
             current.ViewModelState?.GetType() != settings.ViewModelState?.GetType()))
        {
            throw new InvalidOperationException(RestorationAlreadyConfigured);
        }
    }

    internal static void Freeze(ref PagePersistence? slot)
    {
        if (Volatile.Read(ref slot) is null)
        {
            Interlocked.CompareExchange(ref slot, _usedWithoutRestoration, null);
        }
    }

    internal static PagePersistence? Read(ref PagePersistence? slot)
    {
        var current = Volatile.Read(ref slot);
        return ReferenceEquals(current, _usedWithoutRestoration) ? null : current;
    }
}
