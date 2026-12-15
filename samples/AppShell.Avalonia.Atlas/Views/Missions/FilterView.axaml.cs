namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellOverlay<FilterViewModel>]
public sealed partial class FilterView : UserControl
{
    public FilterView()
    {
        InitializeComponent();
    }
}
