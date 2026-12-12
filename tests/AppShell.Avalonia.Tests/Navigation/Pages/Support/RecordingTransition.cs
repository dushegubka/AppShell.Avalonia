namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using global::Avalonia;
using global::Avalonia.Animation;

internal sealed class RecordingTransition : IPageTransition
{
    public int Calls { get; private set; }

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.CompletedTask;
    }
}
