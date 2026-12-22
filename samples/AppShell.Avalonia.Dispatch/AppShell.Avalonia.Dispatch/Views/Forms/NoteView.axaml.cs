using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Forms;
using AppShell.Avalonia.Overlays.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Forms;

[AppShellOverlay<NoteViewModel>(Name = "Note")]
public sealed partial class NoteView : UserControl
{
    public NoteView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public NoteView(NoteViewModel model) : this()
    {
        DataContext = model;
    }
}
