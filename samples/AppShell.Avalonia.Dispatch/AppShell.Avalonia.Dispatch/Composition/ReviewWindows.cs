namespace AppShell.Avalonia.Dispatch.Composition;

using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.Views;
using global::AppShell.Avalonia.Navigation.Windows;

internal sealed class ReviewWindows : IReviewWindows
{
    private readonly IServiceProvider _services;

    public ReviewWindows(IServiceProvider services)
    {
        _services = services;
    }

    public bool Available => OperatingSystem.IsWindows();

    public async Task DuplicateAsync(DeskState state, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var copy = await _services.OpenShellWindowAsync<MirrorWindow>();
        try
        {
            await copy.RestoreAsync(state, token);
        }
        catch
        {
            copy.Close();
            throw;
        }
    }

    public async Task OpenAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var window = await _services.OpenShellWindowAsync<MainWindow>();
        await window.OpenRequestsAsync(token);
    }
}
