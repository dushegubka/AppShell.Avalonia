namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellOverlay<PlanViewModel>]
public sealed partial class PlanView : UserControl
{
    public PlanView()
    {
        InitializeComponent();
    }
}
