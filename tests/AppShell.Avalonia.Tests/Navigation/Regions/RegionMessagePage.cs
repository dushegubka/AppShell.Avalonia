namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<RegionMessageViewModel>(RestoreKey = "mail")]
internal sealed class RegionMessagePage : ContentPage
{
    public RegionMessagePage(RegionMessageViewModel viewModel)
    {
        DataContext = viewModel;
    }
}
