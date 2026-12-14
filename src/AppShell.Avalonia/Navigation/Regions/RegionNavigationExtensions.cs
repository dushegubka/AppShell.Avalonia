namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Pages;

/// <summary>Opens an existing model through the application's data templates.</summary>
public static class RegionNavigationExtensions
{
    extension(IRegionNavigation navigation)
    {
        public Task<NavigationResult> PushAsync(object viewModel, CancellationToken cancellationToken = default) =>
            navigation.PushAsync(new ShellPageRequest(viewModel), cancellationToken);

        public Task<NavigationResult>
            ReplaceStackAsync(object viewModel, CancellationToken cancellationToken = default) =>
            navigation.ReplaceStackAsync(new ShellPageRequest(viewModel), cancellationToken);
    }
}
