namespace AppShell.Avalonia.Meridian.Views.Moves;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;

[AppShellOverlay<MoveViewModel>]
public sealed partial class MoveView : UserControl
{
    public MoveView()
    {
        InitializeComponent();
    }
}
