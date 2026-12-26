namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class LabTaskViewModel
{
    private readonly LabTaskLink _task;

    public LabTaskViewModel(PageContext<LabTaskLink> context)
    {
        _task = context.Input;
    }

    public LabTaskLink Task => _task;
}
