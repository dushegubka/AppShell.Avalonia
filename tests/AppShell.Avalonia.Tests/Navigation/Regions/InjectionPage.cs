namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class InjectionPage : ContentPage
{
    public InjectionPage(INavigator navigation)
    {
        NavigationService = navigation;
    }

    public INavigator NavigationService { get; }
}
