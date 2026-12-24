namespace AppShell.Avalonia.Navigation.Registration;

using Contracts;
using global::Avalonia.Controls;
using Pages;
using Regions;
using State;

/// <summary>A registered page that accepts an input value.</summary>
public sealed class ShellPageTarget<TInput> : IPageTarget, IReplayTarget
{
    private PagePersistence? _persistence;

    private ShellPageTarget(Type viewModelType)
    {
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget<TInput> ForRegistration<TViewModel>() where TViewModel : class =>
        new(typeof(TViewModel));

    PagePersistence? IReplayTarget.Persistence => PagePersistence.Read(ref _persistence);
    void IReplayTarget.FreezePersistence() => PagePersistence.Freeze(ref _persistence);

    /// <summary>Configures a stable key and returns this target. Configure restoration before using the target.</summary>
    /// <exception cref="InvalidOperationException">The target was used without restoration or has different settings.</exception>
    public ShellPageTarget<TInput> WithRestoration(string key, int version = 1) =>
        ConfigureRestoration(new PagePersistence(key, version));

    /// <summary>Configures restoration of the ViewModel's <see cref="IRestorable{TState}"/> state and returns this target.</summary>
    /// <exception cref="ArgumentException">The declared ViewModel type does not implement <see cref="IRestorable{TState}"/>.</exception>
    /// <exception cref="InvalidOperationException">The target was used without restoration or has different settings.</exception>
    public ShellPageTarget<TInput> WithRestoration<TState>(string key, int version = 1) =>
        ConfigureRestoration(PagePersistence.ForViewModel<TState>(ViewModelType, key, version));

    private ShellPageTarget<TInput> ConfigureRestoration(PagePersistence persistence)
    {
        PagePersistence.Configure(ref _persistence, persistence);
        return this;
    }

    ShellPageRequest? IReplayTarget.Prepare(NavigationRegion navigation, object? context, PageOptions? options) =>
        navigation.Pages.CreateRequest(this, new PageContext<TInput>(((PageContext<TInput>)context!).Input), options);

    StateValue<T>? IReplayTarget.EncodeInput<T>(object? context, IStateCodec<T> codec) =>
        new StateValue<T>(codec.Encode(((PageContext<TInput>)context!).Input));

    object IReplayTarget.DecodeInput<T>(StateValue<T>? input, IStateCodec<T> codec) =>
        input is { } data
            ? new PageContext<TInput>(codec.Decode<TInput>(data.Value))
            : throw new InvalidDataException();

    internal Type ViewModelType { get; }
    internal object? Identity { get; private init; }

    internal Func<ShellPageTarget<TInput>, NavigationRegion, PageContext<TInput>, ShellPageContent>? Factory
    {
        get;
        private init;
    }

    /// <summary>Creates a typed page target with a compile-time factory for regions without a container.</summary>
    public static ShellPageTarget<TInput> Create<TViewModel>(
        Func<INavigator, PageContext<TInput>, TViewModel> viewModelFactory,
        Func<TViewModel, Page> pageFactory) where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(viewModelFactory);
        ArgumentNullException.ThrowIfNull(pageFactory);
        return new ShellPageTarget<TInput>(typeof(TViewModel))
        {
            // A keyed stack entry must not keep this factory or its captures alive.
            Identity = new object(),
            Factory = (target, region, input) =>
                RegionPageFactory.Create(region.Session, viewModelFactory(region, input), pageFactory, target, input)
        };
    }
}
