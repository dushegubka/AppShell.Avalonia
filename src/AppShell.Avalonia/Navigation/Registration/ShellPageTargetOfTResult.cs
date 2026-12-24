namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Pages;

/// <summary>A registered page that accepts input and can return a result when it closes.</summary>
public sealed class ShellPageTarget<TInput, TResult> : IPageTarget
{
    private ShellPageTarget(Type viewModelType)
    {
        ViewModelType = viewModelType;
    }

    /// <summary>Create one address for manual registration. Use the same instance for all navigation calls.</summary>
    public static ShellPageTarget<TInput, TResult> ForRegistration<TViewModel>() where TViewModel : class =>
        new(typeof(TViewModel));

    internal Type ViewModelType { get; }
    internal object? Identity { get; private init; }
    internal Func<NavigationRegion, PageContext<TInput, TResult>, ShellPageContent>? Factory { get; private init; }

    /// <summary>Creates a typed page target with a compile-time factory for regions without a container.</summary>
    public static ShellPageTarget<TInput, TResult> Create<TViewModel>(
        Func<INavigator, PageContext<TInput, TResult>, TViewModel> viewModelFactory,
        Func<TViewModel, Page> pageFactory) where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(viewModelFactory);
        ArgumentNullException.ThrowIfNull(pageFactory);
        return new ShellPageTarget<TInput, TResult>(typeof(TViewModel))
        {
            // A keyed stack entry must not keep this factory or its captures alive.
            Identity = new object(),
            Factory = (region, input) =>
                RegionPageFactory.Create(region.Session, viewModelFactory(region, input), pageFactory)
        };
    }
}
