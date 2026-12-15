namespace AppShell.Avalonia.Meridian.Views.Moves;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;

[AppShellOverlay<HandlingViewModel>]
public sealed partial class HandlingView : UserControl
{
    public HandlingView()
    {
        InitializeComponent();
    }
}
