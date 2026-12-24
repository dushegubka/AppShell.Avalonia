namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using State;
using Contracts;
using Regions;
using Pages;

/// <summary>A generated page with no required navigation input.</summary>
public sealed class ShellPageTarget : IPageTarget, IReplayTarget
{
    private PagePersistence? _persistence;

    private ShellPageTarget(Type viewModelType)
    {
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget ForRegistration<TViewModel>() where TViewModel : class => new(typeof(TViewModel));

    PagePersistence? IReplayTarget.Persistence => PagePersistence.Read(ref _persistence);
    void IReplayTarget.FreezePersistence() => PagePersistence.Freeze(ref _persistence);

    /// <summary>Configures a stable key and returns this target. Configure restoration before using the target.</summary>
    /// <exception cref="InvalidOperationException">The target was used without restoration or has different settings.</exception>
    public ShellPageTarget WithRestoration(string key, int version = 1) =>
        ConfigureRestoration(new PagePersistence(key, version));

    /// <summary>Configures restoration of the ViewModel's <see cref="IRestorable{TState}"/> state and returns this target.</summary>
    /// <exception cref="ArgumentException">The declared ViewModel type does not implement <see cref="IRestorable{TState}"/>.</exception>
    /// <exception cref="InvalidOperationException">The target was used without restoration or has different settings.</exception>
    public ShellPageTarget WithRestoration<TState>(string key, int version = 1) =>
        ConfigureRestoration(PagePersistence.ForViewModel<TState>(ViewModelType, key, version));

    private ShellPageTarget ConfigureRestoration(PagePersistence persistence)
    {
        PagePersistence.Configure(ref _persistence, persistence);
        return this;
    }

    ShellPageRequest? IReplayTarget.Prepare(NavigationRegion navigation, object? context, PageOptions? options) =>
        navigation.Pages.CreateRequest(this, options);

    StateValue<T>? IReplayTarget.EncodeInput<T>(object? context, IStateCodec<T> codec) =>
        null;

    object? IReplayTarget.DecodeInput<T>(StateValue<T>? input, IStateCodec<T> codec) =>
        input.HasValue ? throw new InvalidDataException() : null;

    internal Type ViewModelType { get; }
    internal object? Identity { get; private init; }
    internal Func<ShellPageTarget, NavigationRegion, ShellPageContent>? Factory { get; private init; }

    public static ShellPageTarget Create<TViewModel>(Func<INavigator, TViewModel> viewModelFactory,
        Func<TViewModel, Page> pageFactory) where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(viewModelFactory);
        ArgumentNullException.ThrowIfNull(pageFactory);
        return new ShellPageTarget(typeof(TViewModel))
        {
            // A keyed stack entry must not keep this factory or its captures alive.
            Identity = new object(),
            Factory = (target, region) =>
                RegionPageFactory.Create(region.Session, viewModelFactory(region), pageFactory, target)
        };
    }
}
