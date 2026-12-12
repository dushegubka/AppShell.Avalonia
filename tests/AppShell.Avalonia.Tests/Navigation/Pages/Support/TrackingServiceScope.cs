namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using Microsoft.Extensions.DependencyInjection;

internal sealed class TrackingServiceScope : IServiceScope, IAsyncDisposable
{
    public TrackingServiceScope(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }

    public IServiceProvider ServiceProvider { get; }
    public int DisposeCount { get; private set; }

    public void Dispose() => throw new NotSupportedException();

    public ValueTask DisposeAsync()
    {
        DisposeCount++;
        return ValueTask.CompletedTask;
    }
}
