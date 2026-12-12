namespace AppShell.Avalonia.Navigation;

/// <summary>Works with individual page instances in the selected section.</summary>
public interface IAppShellStackNavigation : IAppShellNavigation
{
    Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default);
    Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default);
    Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default);
}
