namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using State;
using Contracts;
using Regions;
using Pages;

/// <summary>A generated page with no required navigation input.</summary>
public sealed class ShellPageTarget : IPageTarget, IReplayTarget
{
    private ShellPageTarget(Type viewModelType)
    {
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget ForRegistration<TModel>() where TModel : class => new(typeof(TModel));

    private PagePersistence? Persistence { get; init; }
    PagePersistence? IReplayTarget.Persistence => Persistence;

    /// <summary>Returns a copy with a stable key. Use the returned target for both registration and navigation.</summary>
    public ShellPageTarget WithRestoration(string key, int version = 1) =>
        Copy(new PagePersistence(key, version));

    /// <summary>Also save the model's IRestorable state using its declared type.</summary>
    public ShellPageTarget WithRestoration<TState>(string key, int version = 1) =>
        Copy(new PagePersistence(key, version, new ModelState<TState>()));

    private ShellPageTarget Copy(PagePersistence persistence) => new(ViewModelType)
    {
        Identity = Identity is null ? null : new object(),
        Factory = Factory,
        Persistence = persistence
    };

    ShellPageRequest? IReplayTarget.Prepare(NavigationRegion navigation, object? context, PageOptions? options) =>
        navigation.Pages.CreateRequest(this, options);

    StateValue<T>? IReplayTarget.EncodeInput<T>(object? context, IStateCodec<T> codec) =>
        null;

    object? IReplayTarget.DecodeInput<T>(StateValue<T>? input, IStateCodec<T> codec) =>
        input.HasValue ? throw new InvalidDataException() : null;

    internal Type ViewModelType { get; }
    internal object? Identity { get; private init; }
    internal Func<ShellPageTarget, NavigationRegion, ShellPageContent>? Factory { get; private init; }

    public static ShellPageTarget Create<TModel>(Func<INavigator, TModel> modelFactory,
        Func<TModel, Page> pageFactory) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(modelFactory);
        ArgumentNullException.ThrowIfNull(pageFactory);
        return new ShellPageTarget(typeof(TModel))
        {
            // A keyed stack entry must not keep this factory or its captures alive.
            Identity = new object(),
            Factory = (target, region) =>
                RegionPageFactory.Create(region.Session, modelFactory(region), pageFactory, target)
        };
    }
}
