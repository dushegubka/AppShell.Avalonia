using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Forms;
using AppShell.Avalonia.Overlays.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Forms;

[AppShellOverlay<RevisionViewModel>(Name = "Revision")]
public sealed partial class RevisionView : UserControl
{
    public RevisionView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public RevisionView(RevisionViewModel model) : this()
    {
        DataContext = model;
    }
}
