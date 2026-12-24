namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;

[DeepLink("store://flight/{number:int}", Section = "main", Reuse = ShellPageReuse.ReuseCurrent,
    DuplicatePolicy = ShellPageDuplicatePolicy.Join)]
[AppShellPage<FlightStatusViewModel>(RestoreKey = "flight")]
internal sealed class FlightStatusPage : ContentPage
{
    public FlightStatusPage(FlightStatusViewModel viewModel)
    {
        DataContext = viewModel;
    }
}
