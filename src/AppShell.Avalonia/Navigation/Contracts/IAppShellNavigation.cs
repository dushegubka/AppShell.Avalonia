namespace AppShell.Avalonia.Navigation;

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
