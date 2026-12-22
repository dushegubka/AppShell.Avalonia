using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Forms;
using AppShell.Avalonia.Overlays.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace AppShell.Avalonia.Dispatch.Views.Forms;

[AppShellOverlay<FilterViewModel>(Name = "Filter")]
public sealed partial class FilterView : UserControl
{
    public FilterView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public FilterView(FilterViewModel model) : this()
    {
        DataContext = model;
    }
}
