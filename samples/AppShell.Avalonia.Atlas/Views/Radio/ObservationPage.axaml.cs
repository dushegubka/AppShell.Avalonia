namespace AppShell.Avalonia.Atlas.Views.Radio;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Radio;

[AppShellPage<ObservationViewModel>]
public sealed partial class ObservationPage : ContentPage
{
    public ObservationPage()
    {
        InitializeComponent();
    }
}
