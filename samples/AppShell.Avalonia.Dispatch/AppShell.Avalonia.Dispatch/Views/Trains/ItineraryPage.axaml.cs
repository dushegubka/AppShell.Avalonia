using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Trains;
using AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Trains;

[AppShellPage<ItineraryViewModel>(Name = "Itinerary", RestoreKey = "itinerary")]
public sealed partial class ItineraryPage : ContentPage
{
    public ItineraryPage()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public ItineraryPage(ItineraryViewModel model) : this()
    {
        DataContext = model;
    }
}
