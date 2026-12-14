namespace AppShell.Avalonia.Navigation.Guards;

using global::Avalonia.Controls;

/// <summary>Temporarily supplies the same operation token to both kinds of leave check.</summary>
internal readonly struct PageLeaveCancellation : IDisposable
{
    private readonly Page? _origin;
    private readonly Func<NavigatingFromEventArgs, Task>? _validate;
    private readonly PageLeaveGuard? _command;
    private readonly PageLeaveCallback? _callback;
    private readonly CancellationToken _previousCommand;
    private readonly CancellationToken? _previousCallback;
    private readonly CancellationTokenSource? _linked;

    internal PageLeaveCancellation(PageLeaveGuard? command, PageLeaveCallback? callback,
        CancellationToken cancellationToken, CancellationToken attachmentToken, Page? origin)
    {
        if (origin is not null)
        {
            // The application may already have asynchronous Navigating handlers.
            // Check the tokens after those handlers, before Avalonia commits the pop.
            _origin = origin;
            _validate = CheckBeforePop(cancellationToken, attachmentToken);
            origin.Navigating += _validate;
        }

        if (command is null && callback is null)
        {
            return;
        }

        _command = command;
        _callback = callback;
        if (cancellationToken.CanBeCanceled && attachmentToken.CanBeCanceled)
        {
            _linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, attachmentToken);
        }

        var token = _linked?.Token ?? (cancellationToken.CanBeCanceled ? cancellationToken : attachmentToken);
        if (command is not null)
        {
            _previousCommand = command.NavigationCancellation;
            command.NavigationCancellation = token;
        }

        if (callback is not null)
        {
            _previousCallback = callback.NavigationToken;
            callback.NavigationToken = token;
        }
    }

    private static Func<NavigatingFromEventArgs, Task> CheckBeforePop(CancellationToken caller,
        CancellationToken attachment) => args =>
    {
        args.Cancel |= caller.IsCancellationRequested || attachment.IsCancellationRequested;
        return Task.CompletedTask;
    };

    public void Dispose()
    {
        if (_origin is not null)
        {
            _origin.Navigating -= _validate;
        }

        if (_command is not null)
        {
            _command.NavigationCancellation = _previousCommand;
        }

        if (_callback is not null)
        {
            _callback.NavigationToken = _previousCallback;
        }

        _linked?.Dispose();
    }
}
