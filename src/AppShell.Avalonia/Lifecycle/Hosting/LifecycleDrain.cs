namespace AppShell.Avalonia.Lifecycle.Hosting;

/// <summary>Reserve a place before the corresponding page scope in the session release queue.</summary>
internal sealed class LifecycleDrain : IAsyncDisposable
{
    private readonly Task _completion;

    internal LifecycleDrain(Task completion)
    {
        _completion = completion;
    }

    public ValueTask DisposeAsync() => new(_completion);
}
