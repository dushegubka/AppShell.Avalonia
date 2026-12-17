namespace AppShell.Avalonia.Tests.Navigation.Windows.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class ReportWindow : Window
{
    private readonly AppShellSession _session;
    private readonly INavigator _navigator;
    private readonly WindowResource _resource;

    public ReportWindow(AppShellSession session, INavigator navigator, WindowResource resource)
    {
        _session = session;
        _navigator = navigator;
        _resource = resource;
        InitialLimit = session.MaxPendingNavigations;
    }

    internal int InitialLimit { get; }
    internal AppShellSession Session => _session;
    internal INavigator Navigator => _navigator;
    internal WindowResource Resource => _resource;
}
