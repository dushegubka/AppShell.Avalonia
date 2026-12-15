namespace AppShell.Avalonia.Meridian.Views.Moves;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Meridian.ViewModels.Moves;

[AppShellOverlay<ConnectionViewModel>]
public sealed partial class ConnectionView : UserControl
{
    public ConnectionView()
    {
        InitializeComponent();
    }
}
