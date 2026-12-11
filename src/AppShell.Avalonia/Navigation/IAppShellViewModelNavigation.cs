namespace AppShell.Avalonia.Navigation;

using System.Runtime.CompilerServices;

/// <summary>Opens pages by ViewModel type or from an existing ViewModel.</summary>
public interface IAppShellViewModelNavigation
{
    /// <summary>Opens the mapped page through DI for the specified ViewModel type.</summary>
    Task<NavigationResult> PushViewModelAsync<TViewModel>(CancellationToken cancellationToken = default)
        where TViewModel : class;

    /// <summary>Displays the supplied ViewModel, whose lifetime remains with its owner.</summary>
    Task<NavigationResult> PushViewModelAsync(object viewModel, CancellationToken cancellationToken = default);

    [OverloadResolutionPriority(-1)]
    Task<NavigationResult> PushViewModelAsync<TViewModel>(ShellPageOptions options,
        CancellationToken cancellationToken = default) where TViewModel : class => throw new NotSupportedException();

    [OverloadResolutionPriority(-1)]
    Task<NavigationResult> PushViewModelAsync(object viewModel, ShellPageOptions options,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
