namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::Avalonia.Controls;
using State;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Pages;

/// <summary>A registered page that accepts an input value.</summary>
public sealed class ShellPageTarget<TInput> : IPageTarget, IReplayTarget
{
    private ShellPageTarget(Type viewModelType)
    {
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget<TInput> ForRegistration<TModel>() where TModel : class => new(typeof(TModel));

    private PagePersistence? Persistence { get; init; }
    PagePersistence? IReplayTarget.Persistence => Persistence;

    /// <summary>Returns a copy with a stable key. Use the returned target for both registration and navigation.</summary>
    public ShellPageTarget<TInput> WithRestoration(string key, int version = 1) =>
        Copy(new PagePersistence(key, version));

    /// <summary>Also save the model's IRestorable state using its declared type.</summary>
    public ShellPageTarget<TInput> WithRestoration<TState>(string key, int version = 1) =>
        Copy(new PagePersistence(key, version, new ModelState<TState>()));

    private ShellPageTarget<TInput> Copy(PagePersistence persistence) => new(ViewModelType)
    {
        Identity = Identity is null ? null : new object(),
        Factory = Factory,
        Persistence = persistence
    };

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
    public static ShellPageTarget<TInput> Create<TModel>(
        Func<INavigator, PageContext<TInput>, TModel> modelFactory,
        Func<TModel, Page> pageFactory) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(modelFactory);
        ArgumentNullException.ThrowIfNull(pageFactory);
        return new ShellPageTarget<TInput>(typeof(TModel))
        {
            // A keyed stack entry must not keep this factory or its captures alive.
            Identity = new object(),
            Factory = (target, region, input) =>
                RegionPageFactory.Create(region.Session, modelFactory(region, input), pageFactory, target, input)
        };
    }
}
