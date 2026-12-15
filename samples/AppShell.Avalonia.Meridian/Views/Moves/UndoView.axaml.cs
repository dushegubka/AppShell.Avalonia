namespace AppShell.Avalonia.Meridian.Views.Moves;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;

[AppShellOverlay<UndoViewModel>]
public sealed partial class UndoView : UserControl
{
    public UndoView()
    {
        InitializeComponent();
    }
}
