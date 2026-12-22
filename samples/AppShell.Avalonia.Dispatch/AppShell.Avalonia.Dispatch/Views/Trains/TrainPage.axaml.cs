using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Trains;
using AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;
using AppShell.Avalonia.Navigation.DeepLinks;
using AppShell.Avalonia.Navigation.Pages;

namespace AppShell.Avalonia.Dispatch.Views.Trains;

[AppShellPage<TrainViewModel>(Name = "Train", RestoreKey = "train")]
[DeepLink("dispatch://train/{number:int}", Section = DeskSections.Trains, Reuse = ShellPageReuse.PopToExisting,
    ReturnToPreviousSectionOnBack = true)]
public sealed partial class TrainPage : ContentPage
{
    public TrainPage()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public TrainPage(TrainViewModel model) : this()
    {
        DataContext = model;
    }
}
