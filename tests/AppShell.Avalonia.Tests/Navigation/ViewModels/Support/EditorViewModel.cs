namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class EditorViewModel : IAsyncDisposable
{
    public EditorViewModel(INavigator navigation)
    {
        Navigation = navigation;
    }

    public INavigator Navigation { get; }
    public string? Text { get; init; }
    public bool IsDisposed { get; private set; }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}
