namespace AppShell.Avalonia.Tests.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Animation;

internal sealed class PendingDrawerTransition : IPageTransition
{
    internal List<(Visual? From, Visual? To, bool Forward, CancellationToken Token, TaskCompletionSource Completion)>
        Calls { get; } = [];

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        // Deliberately finish after cancellation to expose stale cleanup from the previous direction.
        var completion = new TaskCompletionSource();
        Calls.Add((from, to, forward, cancellationToken, completion));
        return completion.Task;
    }
}
