namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using global::Avalonia;
using global::Avalonia.Animation;

internal sealed class PageScopeNavigationPausedTransition : IPageTransition
{
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Started => _started.Task;

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        _started.TrySetResult();
        return _finished.Task;
    }

    public void Finish() => _finished.TrySetResult();
}
