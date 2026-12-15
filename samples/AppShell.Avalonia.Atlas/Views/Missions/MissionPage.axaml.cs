namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;
using global::AppShell.Avalonia.Navigation.DeepLinks;

[AppShellPage<MissionViewModel>]
[DeepLink("atlas://missions/{id:int}", Section = "missions", ReturnToPreviousSectionOnBack = true)]
public sealed partial class MissionPage : ContentPage
{
    public MissionPage()
    {
        InitializeComponent();
    }
}
