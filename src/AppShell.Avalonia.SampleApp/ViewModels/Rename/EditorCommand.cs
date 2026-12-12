namespace AppShell.Avalonia.SampleApp.ViewModels.Rename;

using System.Windows.Input;

internal sealed class EditorCommand : ICommand
{
    private readonly Action _execute;

    public EditorCommand(Action execute)
    {
        _execute = execute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => _execute();
}
