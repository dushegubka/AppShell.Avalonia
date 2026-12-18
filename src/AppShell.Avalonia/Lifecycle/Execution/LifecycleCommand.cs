namespace AppShell.Avalonia.Lifecycle.Execution;

using System.Windows.Input;

internal sealed class LifecycleCommand : ICommand
{
    private readonly Func<bool> _available;
    private readonly Action _execute;

    internal LifecycleCommand(Func<bool> available, Action execute)
    {
        _available = available;
        _execute = execute;
    }

    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _available();

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute();
        }
    }

    internal void Refresh(ShellLifecycle owner)
    {
        foreach (var handler in Delegate.EnumerateInvocationList(CanExecuteChanged))
        {
            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception error)
            {
                owner.ReportError(error);
            }
        }
    }
}
