namespace AppShell.Avalonia.Navigation.Panes;

using global::AppShell.Avalonia.Notifications;
using System.Windows.Input;

internal sealed class PaneCommand : ICommand
{
    private readonly NavigationPane _pane;
    private bool _enabled;

    internal PaneCommand(NavigationPane pane)
    {
        _pane = pane;
        _enabled = CanExecute(null);
    }

    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _pane.IsAvailable;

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
            ObserverDelivery.Notify(CanExecuteChanged, this);
        }
    }
}
