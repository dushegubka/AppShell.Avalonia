namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Contracts;
using Regions;
using Pages;

/// <summary>A generated page with no required navigation input.</summary>
public sealed class ShellPageTarget : IPageTarget
{
    public ShellPageTarget(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        ViewModelType = viewModelType;
    }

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
