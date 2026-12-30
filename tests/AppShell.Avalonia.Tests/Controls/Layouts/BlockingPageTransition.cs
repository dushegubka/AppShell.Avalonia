namespace AppShell.Avalonia.Tests.Controls.Layouts;

using global::Avalonia;
using global::Avalonia.Animation;

internal sealed class BlockingPageTransition : IPageTransition
{
    internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal CancellationToken Token { get; private set; }

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        Token = cancellationToken;
        Started.TrySetResult();
        return Task.Delay(Timeout.Infinite, cancellationToken);
    }
}
