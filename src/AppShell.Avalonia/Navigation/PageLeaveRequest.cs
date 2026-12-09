namespace AppShell.Avalonia.Navigation;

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

    /// <summary>Acquires a deferral before the command returns. Disposing an unanswered deferral rejects navigation.</summary>
    public IDisposable GetDeferral()
    {
        if (Interlocked.Exchange(ref _deferred, 1) != 0)
        {
            throw new InvalidOperationException(DeferralAlreadyAcquired);
        }

        return new Deferral(this);
    }

    internal Task<bool> WaitForDecisionAsync()
    {
        if (Volatile.Read(ref _deferred) == 0)
        {
            Deny();
        }

        return _decision.Task.WaitAsync(CancellationToken);
    }

    private sealed class Deferral : IDisposable
    {
        private readonly PageLeaveRequest _request;

        public Deferral(PageLeaveRequest request)
        {
            _request = request;
        }

        public void Dispose() => _request.Deny();
    }
}
