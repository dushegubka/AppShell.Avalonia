namespace AppShell.Avalonia.Atlas.Views.Missions;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;

[AppShellOverlay<UndoViewModel>]
public sealed partial class UndoView : UserControl
{
    public UndoView()
    {
        InitializeComponent();
    }
}
