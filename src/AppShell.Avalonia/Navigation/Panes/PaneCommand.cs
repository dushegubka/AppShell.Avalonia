namespace AppShell.Avalonia.Navigation.Panes;

using System.Windows.Input;

internal sealed class PaneCommand : ICommand
{
    private readonly NavigationPane _pane;
    private readonly bool _back;
    private bool _enabled;

    internal PaneCommand(NavigationPane pane, bool back)
    {
        _pane = pane;
        _back = back;
        _enabled = CanExecute(null);
    }

    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _back ? !_pane.IsVisible : _pane.IsAvailable;

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _pane.Select();
        }
    }

    internal void Refresh()
    {
        var enabled = CanExecute(null);
        if (_enabled != enabled)
        {
            _enabled = enabled;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
