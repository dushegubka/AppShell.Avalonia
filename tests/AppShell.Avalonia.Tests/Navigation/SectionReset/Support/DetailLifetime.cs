namespace AppShell.Avalonia.Tests.Navigation.SectionReset.Support;

internal sealed class DetailLifetime : IAsyncDisposable
{
    public bool Released { get; private set; }

    public ValueTask DisposeAsync()
    {
        Released = true;
        return ValueTask.CompletedTask;
    }
}
