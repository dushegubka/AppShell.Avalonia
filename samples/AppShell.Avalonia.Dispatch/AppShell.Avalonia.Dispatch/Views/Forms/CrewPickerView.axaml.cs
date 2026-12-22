using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Forms;
using AppShell.Avalonia.Overlays.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Forms;

[AppShellOverlay<CrewPickerViewModel>(Name = "CrewPicker")]
public sealed partial class CrewPickerView : UserControl
{
    public CrewPickerView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public CrewPickerView(CrewPickerViewModel model) : this()
    {
        DataContext = model;
    }
}
