namespace AppShell.Avalonia.Controls.Commands;

using System.Windows.Input;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::AppShell.Avalonia.Notifications;

/// <summary>Route overflow selection to the local selector, independently of any shell navigation.</summary>
internal sealed class MenuSelectionCommand : ICommand
{
    private readonly ShellNavigationView _view;

    internal MenuSelectionCommand(ShellNavigationView view)
    {
        _view = view;
    }

    public event EventHandler? CanExecuteChanged;
    internal void Invalidate() => ObserverDelivery.Notify(CanExecuteChanged, this);

    public bool CanExecute(object? parameter) => IndexOf(parameter) >= 0;

    public void Execute(object? parameter)
    {
        var index = IndexOf(parameter);
        if (index >= 0)
        {
            _view.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
        }
    }

    private int IndexOf(object? parameter) =>
        parameter is TabItem { IsEffectivelyEnabled: true } tab ? _view.IndexFromContainer(tab) : -1;
}
