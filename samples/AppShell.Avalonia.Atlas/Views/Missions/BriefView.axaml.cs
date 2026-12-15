namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellOverlay<BriefViewModel>]
public sealed partial class BriefView : UserControl
{
    public BriefView()
    {
        InitializeComponent();
    }
}
