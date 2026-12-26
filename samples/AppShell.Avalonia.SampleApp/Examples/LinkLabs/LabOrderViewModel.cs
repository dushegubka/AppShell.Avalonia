namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class LabOrderViewModel
{
    private readonly LabOrderLink _order;

    public LabOrderViewModel(PageContext<LabOrderLink> context)
    {
        _order = context.Input;
    }

    public LabOrderLink Order => _order;
}
