namespace AppShell.Avalonia.SampleApp.ViewModels.Rename;

using System.Windows.Input;
using global::AppShell.Avalonia.Navigation.Guards;

internal sealed class LeavePageCommand : ICommand
{
    private readonly PageRenameViewModel _editor;

    public LeavePageCommand(PageRenameViewModel editor)
    {
        _editor = editor;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

    public async void Execute(object? parameter)
    {
        if (parameter is PageLeaveRequest request)
        {
            await _editor.DecideLeaveAsync(request);
        }
    }
}
