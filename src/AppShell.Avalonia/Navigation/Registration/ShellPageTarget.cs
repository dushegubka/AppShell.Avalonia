namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Pages;

/// <summary>A registered page that accepts an input value.</summary>
public sealed class ShellPageTarget<TInput> : IPageTarget
{
    /// <summary>Creates a registration identity. Save and register this exact instance with MapWithPageScope.
    /// Use the generated address for an existing registration.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public ShellPageTarget(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget<TInput> ForRegistration<TModel>() where TModel : class => new(typeof(TModel));

    internal Type ViewModelType { get; }
    internal object? Identity { get; private init; }
    internal Func<NavigationRegion, PageContext<TInput>, ShellPageContent>? Factory { get; private init; }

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
            Factory = (region, input) =>
                RegionPageFactory.Create(region.Session, modelFactory(region, input), pageFactory)
        };
    }
}
