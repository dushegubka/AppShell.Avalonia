using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Trains;
using AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Trains;

[AppShellPage<CheckpointViewModel>(Name = "Checkpoint")]
public sealed partial class CheckpointPage : ContentPage
{
    public CheckpointPage()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public CheckpointPage(CheckpointViewModel model) : this()
    {
        DataContext = model;
    }
}
