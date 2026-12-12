namespace AppShell.Avalonia.Navigation.Contracts;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;

public interface IAppShellNavigation
{
    NavigationSnapshot Current { get; }
    bool CanGoBack { get; }
    event EventHandler<NavigationSnapshot>? Changed;

    Task<NavigationResult> SelectSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);
    Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default);
    Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default);
    Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);
}
