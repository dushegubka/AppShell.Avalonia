namespace AppShell.Avalonia.Tests.Navigation.Events;

using global::AppShell.Avalonia.Navigation.Events;

internal sealed class PushObserver : IObserver<PagePushed>
{
    public int Count { get; private set; }
    public int Completed { get; private set; }

    public void OnCompleted() => Completed++;
    public void OnError(Exception error) => throw new InvalidOperationException(null, error);
    public void OnNext(PagePushed value) => Count++;
}
