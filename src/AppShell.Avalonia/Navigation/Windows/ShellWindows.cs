namespace AppShell.Avalonia.Navigation.Windows;

using System.Windows.Input;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;

/// <summary>Creates one owned session per desktop window. The factory binds that session to its view.
/// Use one instance per application. Closing a window releases only its own session.</summary>
public sealed class ShellWindows<TRequest>
{
    private const string ReusedWindow = "The window factory must return a new window.";
    private readonly Func<TRequest, AppShellSession, Window> _createWindow;
    private readonly Func<AppShellSession> _createSession;
    private readonly Dictionary<Window, AppShellSession> _sessions = [];
    private volatile IReadOnlyCollection<AppShellSession> _snapshot = Array.Empty<AppShellSession>();

    public ShellWindows(Func<TRequest, AppShellSession, Window> createWindow,
        Func<AppShellSession>? createSession = null)
    {
        ArgumentNullException.ThrowIfNull(createWindow);
        _createWindow = createWindow;
        _createSession = createSession ?? (() => new AppShellSession());
    }

    private ICommand? _openCommand;

    /// <summary>Bind in a desktop view with a non-null command parameter of type TRequest.
    /// No string conversion or global window lookup is performed.</summary>
    public ICommand OpenCommand => _openCommand ??= new OpenWindowCommand<TRequest>(this);

    /// <summary>A snapshot of sessions at the time of access. Opening or closing a window does not
    /// invalidate an existing enumeration. A session in the snapshot may subsequently close.</summary>
    public IReadOnlyCollection<AppShellSession> Sessions => _snapshot;

    public AppShellSession Open(TRequest request)
    {
        Dispatcher.UIThread.VerifyAccess();
        var session = _createSession();
        if (_sessions.ContainsValue(session))
        {
            throw new InvalidOperationException(ReusedWindow);
        }

        Window? window = null;
        try
        {
            var created = _createWindow(request, session);
            if (created.IsVisible || !_sessions.TryAdd(created, session))
            {
                throw new InvalidOperationException(ReusedWindow);
            }

            PublishSessions();
            window = created;
            window.Closed += Closed;
            window.Show();
            return session;
        }
        catch
        {
            if (window is { IsVisible: true })
            {
                try
                {
                    window.Close();
                }
                catch (Exception closeError)
                {
                    System.Diagnostics.Trace.TraceError(closeError.ToString());
                }
            }

            // If Closing vetoed the rollback, the visible window still owns its session.
            if (window is null || !window.IsVisible && Remove(window, out _))
            {
                _ = ReleaseAsync(session);
            }

            throw;
        }
    }

    private void PublishSessions() => _snapshot = Array.AsReadOnly(_sessions.Values.ToArray());

    private bool Remove(Window window, out AppShellSession? session)
    {
        if (!_sessions.Remove(window, out session))
        {
            return false;
        }

        window.Closed -= Closed;
        PublishSessions();
        return true;
    }

    private void Closed(object? sender, EventArgs args)
    {
        if (sender is Window window && Remove(window, out var session))
        {
            _ = ReleaseAsync(session!);
        }
    }

    private static async Task ReleaseAsync(AppShellSession session)
    {
        try
        {
            await session.DisposeAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError(exception.ToString());
        }
    }
}
