namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using System.Windows.Input;
using global::AppShell.Avalonia.Navigation.Guards;

internal sealed class DraftLeaveCommand : ICommand
{
    private readonly Func<CancellationToken, Task<bool>> _confirm;

    public DraftLeaveCommand(Func<CancellationToken, Task<bool>> confirm)
    {
        _confirm = confirm;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

    public async void Execute(object? parameter)
    {
        if (parameter is not PageLeaveRequest request)
            return;

        try
        {
            await request.DecideAsync(_confirm);
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            request.Deny();
        }
    }
}
