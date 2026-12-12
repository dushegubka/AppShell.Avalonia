namespace AppShell.Avalonia.Controls.Commands;

using System.Windows.Input;

internal sealed class NavigationBackCommand : ICommand
{
    private readonly AppShell _shell;
    private bool _executing;

    public NavigationBackCommand(AppShell shell)
    {
        _shell = shell;
    }

    public event EventHandler? CanExecuteChanged;
    public bool IsExecuting => _executing;
    public bool CanExecute(object? parameter) => !_executing && _shell.ShellNavigation.CanGoBack;

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        _executing = true;
        Invalidate();
        try
        {
            await _shell.ShellNavigation.GoBackAsync();
        }
        catch (Exception exception)
        {
            _shell.ReportNavigationFailure(exception);
        }
        finally
        {
            _executing = false;
            Invalidate();
        }
    }

    public void Invalidate() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
