namespace AppShell.Avalonia.Navigation.Guards;

internal sealed class PageLeaveDeferral : IDisposable
{
    private readonly PageLeaveRequest _request;

    public PageLeaveDeferral(PageLeaveRequest request)
    {
        _request = request;
    }

    public void Dispose() => _request.Deny();
}
