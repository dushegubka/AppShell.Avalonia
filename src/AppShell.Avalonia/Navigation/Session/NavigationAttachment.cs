namespace AppShell.Avalonia.Navigation.Session;

/// <summary>Keep the token readable by queued callers after the UI has disposed its source.</summary>
internal sealed class NavigationAttachment
{
    internal CancellationTokenSource Source { get; } = new();
    internal CancellationToken Token { get; }

    internal NavigationAttachment()
    {
        Token = Source.Token;
    }
}
