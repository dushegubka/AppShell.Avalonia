namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

internal sealed class PageLifetime : IAsyncDisposable
{
    internal Func<ValueTask>? OnRelease { get; init; }

    public bool Released { get; private set; }

    public ValueTask DisposeAsync()
    {
        Released = true;
        return OnRelease?.Invoke() ?? ValueTask.CompletedTask;
    }
}
