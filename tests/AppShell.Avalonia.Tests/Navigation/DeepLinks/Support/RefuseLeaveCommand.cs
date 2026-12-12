namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using System.Windows.Input;

internal sealed class RefuseLeaveCommand : ICommand
{
    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter)
    {
        // No explicit Allow: the request must be refused.
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }
}
