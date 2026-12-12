namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using System.Windows.Input;
using global::AppShell.Avalonia.Navigation.Guards;

internal sealed class SectionLeaveCommand : ICommand
{
    private readonly Action<PageLeaveRequest> _run;

    public SectionLeaveCommand(Action<PageLeaveRequest> run)
    {
        _run = run;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

    public void Execute(object? parameter) => _run((PageLeaveRequest)parameter!);
}
