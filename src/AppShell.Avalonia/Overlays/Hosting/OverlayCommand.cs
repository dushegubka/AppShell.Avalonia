namespace AppShell.Avalonia.Overlays.Hosting;

using System.Windows.Input;

internal sealed class OverlayCommand : ICommand
{
    private readonly Action _execute;

    public OverlayCommand(Action execute)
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
