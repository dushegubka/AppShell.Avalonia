namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

internal sealed class RegionFixture : IAsyncDisposable
{
    internal static readonly TimeSpan Timeout = PageScopeNavigationFixture.Timeout;
    internal PageScopeNavigationFixture Window { get; } = new();
    internal NavigationRegion Reader { get; } = new();
    internal NavigationPage Host { get; } = new() { PageTransition = null };
    internal StackPanel Layout { get; } = new();
    internal IAppShellStackNavigation Root => Window.Session.StackNavigation;

    internal RegionFixture()
    {
        ((ContentPage)Window.Section.CurrentPage!).Content = Layout;
        Mount(Reader, Host);
    }

    internal void Mount(NavigationRegion region, NavigationPage host)
    {
        AppShell.SetRegion(host, region);
        Layout.Children.Add(host);
    }

    public ValueTask DisposeAsync() => Window.DisposeAsync();
}
