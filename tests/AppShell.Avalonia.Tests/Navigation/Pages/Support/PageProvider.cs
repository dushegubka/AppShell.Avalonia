namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using global::Avalonia.Threading;

internal sealed class PageProvider : IServiceProvider
{
    private readonly RegisteredPage? _page;

    public PageProvider(RegisteredPage? page)
    {
        _page = page;
    }

    public List<Type> RequestedTypes { get; } = [];
    public bool ResolvedOnUiThread { get; private set; }

    public object? GetService(Type serviceType)
    {
        RequestedTypes.Add(serviceType);
        ResolvedOnUiThread = Dispatcher.UIThread.CheckAccess();
        return serviceType == typeof(RegisteredPage) ? _page : null;
    }
}
