namespace AppShell.Avalonia.Tests.Navigation.Back.Support;

using System.Windows.Input;

internal sealed class SelectionCommand : ICommand
{
    private bool _selected;
    public int Count { get; private set; }
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _selected;

    public void Select()
    {
        _selected = true;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Execute(object? parameter)
    {
        Count++;
        _selected = false;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
