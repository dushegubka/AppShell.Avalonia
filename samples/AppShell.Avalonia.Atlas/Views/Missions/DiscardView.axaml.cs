namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellOverlay<DiscardViewModel>]
public sealed partial class DiscardView : UserControl
{
    public DiscardView()
    {
        InitializeComponent();
    }
}
