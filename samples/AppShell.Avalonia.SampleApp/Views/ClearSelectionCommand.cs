namespace AppShell.Avalonia.SampleApp.Views;

using System.Windows.Input;
using global::Avalonia.Controls;

internal sealed class ClearSelectionCommand : ICommand
{
    private readonly ListBox _list;

    public ClearSelectionCommand(ListBox list)
    {
        _list = list;
        list.SelectionChanged += (_, _) => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _list.SelectedIndex >= 0;
    public void Execute(object? parameter) => _list.UnselectAll();
}
