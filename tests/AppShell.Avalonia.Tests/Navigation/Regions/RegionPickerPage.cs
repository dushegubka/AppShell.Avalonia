namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<RegionPickerViewModel>]
internal sealed class RegionPickerPage : ContentPage
{
    public RegionPickerPage(RegionPickerViewModel viewModel)
    {
        DataContext = viewModel;
    }
}
