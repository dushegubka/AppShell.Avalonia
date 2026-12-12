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

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => Parameters.Add(parameter);
}
