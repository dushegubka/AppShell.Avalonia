namespace AppShell.Avalonia.Navigation.Guards;

/// <summary>Receives the decision from an AppShell CanLeaveCommand invocation.</summary>
public sealed class PageLeaveRequest
{
    private const string DeferralAlreadyAcquired = "Only one deferral can be acquired for a page leave request.";
    private readonly TaskCompletionSource<bool> _decision = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _deferred;

    internal PageLeaveRequest(CancellationToken cancellationToken)
    {
        CancellationToken = cancellationToken;
    }

    /// <summary>Cancels when the pending navigation is no longer valid.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Permits this navigation.</summary>
    public void Allow() => _decision.TrySetResult(true);

    /// <summary>Rejects this navigation.</summary>
    public void Deny() => _decision.TrySetResult(false);

    /// <summary>Defer immediately and use the asynchronous decision. Cancellation or an exception
    /// denies the transition and propagates to the command awaiting this task.</summary>
    public async Task DecideAsync(Func<CancellationToken, Task<bool>> decide)
    {
        ArgumentNullException.ThrowIfNull(decide);
        using var deferral = GetDeferral();
        CancellationToken.ThrowIfCancellationRequested();
        var allowed = await decide(CancellationToken).WaitAsync(CancellationToken).ConfigureAwait(false);
        CancellationToken.ThrowIfCancellationRequested();
        _decision.TrySetResult(allowed);
    }

    /// <summary>Acquires a deferral before the command returns. Disposing an unanswered deferral rejects navigation.</summary>
    public IDisposable GetDeferral()
    {
        if (Interlocked.Exchange(ref _deferred, 1) != 0)
        {
            throw new InvalidOperationException(DeferralAlreadyAcquired);
        }

        return new PageLeaveDeferral(this);
    }

    internal Task<bool> WaitForDecisionAsync()
    {
        if (Volatile.Read(ref _deferred) == 0)
        {
            Deny();
        }

        return _decision.Task.WaitAsync(CancellationToken);
    }
}
