namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class InjectionPage : ContentPage
{
    private readonly INavigator _navigation;
    private readonly AppShellSession _session;

    public InjectionPage(INavigator navigation, AppShellSession session)
    {
        _navigation = navigation;
        _session = session;
    }

    public INavigator NavigationService => _navigation;
    public AppShellSession Session => _session;
}
