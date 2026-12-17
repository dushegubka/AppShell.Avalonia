namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Contracts;
using Regions;
using Pages;

/// <summary>A generated page with no required navigation input.</summary>
public sealed class ShellPageTarget : IPageTarget
{
    private ShellPageTarget(Type viewModelType)
    {
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget ForRegistration<TModel>() where TModel : class => new(typeof(TModel));

    internal Type ViewModelType { get; }
    internal object? Identity { get; private init; }
    internal Func<NavigationRegion, ShellPageContent>? Factory { get; private init; }

    public static ShellPageTarget Create<TModel>(Func<INavigator, TModel> modelFactory,
        Func<TModel, Page> pageFactory) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(modelFactory);
        ArgumentNullException.ThrowIfNull(pageFactory);
        return new ShellPageTarget(typeof(TModel))
        {
            // A keyed stack entry must not keep this factory or its captures alive.
            Identity = new object(),
            Factory = region => RegionPageFactory.Create(region.Session, modelFactory(region), pageFactory)
        };
    }
}
