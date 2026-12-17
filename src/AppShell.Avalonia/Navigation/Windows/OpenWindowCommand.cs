namespace AppShell.Avalonia.Navigation.Windows;

using System.Windows.Input;

internal sealed class OpenWindowCommand<TRequest> : ICommand
{
    private readonly ShellWindows<TRequest> _windows;

    internal OpenWindowCommand(ShellWindows<TRequest> windows)
    {
        _windows = windows;
    }

    // Eligibility depends only on the command parameter.
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is TRequest;

    public void Execute(object? parameter)
    {
        if (parameter is TRequest request)
        {
            _windows.Open(request);
        }
    }
}
