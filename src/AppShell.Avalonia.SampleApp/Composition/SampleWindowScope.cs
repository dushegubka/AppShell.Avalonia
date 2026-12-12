namespace AppShell.Avalonia.SampleApp.Composition;

using global::AppShell.Avalonia.SampleApp.Views;
using Microsoft.Extensions.DependencyInjection;

internal sealed class SampleWindowScope : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    public SampleWindowScope(AsyncServiceScope scope, MainWindow window)
    {
        _scope = scope;
        Window = window;
    }

    public MainWindow Window { get; }
    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}
