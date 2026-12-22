using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Forms;
using AppShell.Avalonia.Overlays.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Forms;

[AppShellOverlay<ConfirmViewModel>(Name = "Confirm")]
public sealed partial class ConfirmView : UserControl
{
    public ConfirmView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public ConfirmView(ConfirmViewModel model) : this()
    {
        DataContext = model;
    }
}
