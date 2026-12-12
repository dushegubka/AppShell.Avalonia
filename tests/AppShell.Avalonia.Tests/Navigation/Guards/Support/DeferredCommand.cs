namespace AppShell.Avalonia.Tests.Navigation.Guards.Support;

using System.Windows.Input;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Guards;

internal sealed class DeferredCommand : ICommand
{
    private TaskCompletionSource<Action<bool>> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task NextInvocation => _answer.Task;
    public int ExecutionCount { get; private set; }
    public CancellationToken CurrentCancellationToken { get; private set; }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

    public void Execute(object? parameter)
    {
        var request = (PageLeaveRequest)parameter!;
        ExecutionCount++;
        CurrentCancellationToken = request.CancellationToken;
        var deferral = request.GetDeferral();

        _answer.SetResult(allow =>
        {
            using (deferral)
            {
                if (allow)
                {
                    request.Allow();
                }
            }
        });
    }

    public async Task<Action<bool>> GetAnswerAsync(Task navigation)
    {
        var answer = _answer.Task;
        (await Task.WhenAny(answer, navigation)).Should().BeSameAs(answer);
        _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return await answer;
    }
}
