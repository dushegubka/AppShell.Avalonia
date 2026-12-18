namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using global::Avalonia;
using global::Avalonia.Animation;

internal sealed class RecordingTransition : IPageTransition
{
    public int Calls => Directions.Count;
    public List<bool> Directions { get; } = [];

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        Directions.Add(forward);
        return Task.CompletedTask;
    }
}
