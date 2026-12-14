namespace AppShell.Avalonia.Tests.Controls.Sections.Support;

using System.Windows.Input;

internal sealed class CountingCommand : ICommand
{
    public List<object?> Parameters { get; } = [];

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public int CanExecuteCalls { get; private set; }

    public bool CanExecute(object? parameter)
    {
        CanExecuteCalls++;
        return true;
    }

    public void Execute(object? parameter) => Parameters.Add(parameter);
}
