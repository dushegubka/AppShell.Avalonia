namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

internal sealed class SharedDraft : IDisposable
{
    public int DisposeCount { get; private set; }

    public void Dispose() => DisposeCount++;
}
