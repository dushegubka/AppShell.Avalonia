namespace AppShell.Avalonia.Navigation.Guards;

using global::Avalonia.Controls;

/// <summary>Keeps the native event subscription stable while a navigation request supplies its own token.</summary>
internal sealed class PageLeaveCallback
{
    private readonly Func<CancellationToken, ValueTask<bool>> _canLeave;
    private readonly CancellationToken _windowLifetime;

    internal PageLeaveCallback(Func<CancellationToken, ValueTask<bool>> canLeave, CancellationToken windowLifetime)
    {
        _canLeave = canLeave;
        _windowLifetime = windowLifetime;
        Handler = OnNavigatingAsync;
    }

    internal Func<NavigatingFromEventArgs, Task> Handler { get; }
    internal CancellationToken? NavigationToken { get; set; }

    private Task OnNavigatingAsync(NavigatingFromEventArgs args) =>
        CheckAsync(args, NavigationToken ?? _windowLifetime);

    internal async Task CheckAsync(NavigatingFromEventArgs args, CancellationToken token)
    {
        if (args.Cancel)
        {
            return;
        }

        try
        {
            var allowed = !token.IsCancellationRequested && await _canLeave(token);
            args.Cancel = !allowed || token.IsCancellationRequested;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            args.Cancel = true;
        }
    }
}
