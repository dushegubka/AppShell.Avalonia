namespace AppShell.Avalonia.Tests.Navigation.Guards.Support;

using System.Windows.Input;
using global::AppShell.Avalonia.Navigation.Guards;

internal sealed class TestCommand : ICommand
{
    private readonly Action<PageLeaveRequest> _run;
    private readonly bool _canExecute;

    public TestCommand(Action<PageLeaveRequest> run, bool canExecute = true)
    {
        _run = run;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => _canExecute && parameter is PageLeaveRequest;

    public void Execute(object? parameter)
    {
        if (parameter is PageLeaveRequest request)
        {
            _run(request);
        }
    }
}
