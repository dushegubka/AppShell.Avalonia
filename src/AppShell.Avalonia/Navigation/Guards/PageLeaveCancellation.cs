namespace AppShell.Avalonia.Navigation.Guards;

internal sealed class PageLeaveCancellation : IDisposable
{
    private readonly PageLeaveGuard _guard;
    private readonly CancellationToken _previous;
    private readonly CancellationTokenSource? _linked;

    public PageLeaveCancellation(PageLeaveGuard guard, CancellationToken cancellationToken,
        CancellationToken attachmentToken)
    {
        _guard = guard;
        _previous = guard.NavigationCancellation;
        if (cancellationToken.CanBeCanceled && attachmentToken.CanBeCanceled)
        {
            _linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, attachmentToken);
        }

        guard.NavigationCancellation = _linked?.Token ??
                                       (cancellationToken.CanBeCanceled ? cancellationToken : attachmentToken);
    }

    public void Dispose()
    {
        _guard.NavigationCancellation = _previous;
        _linked?.Dispose();
    }
}
