namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellOverlay<CrewPickerViewModel>]
public sealed partial class CrewPickerView : UserControl
{
    public CrewPickerView()
    {
        InitializeComponent();
    }
}
