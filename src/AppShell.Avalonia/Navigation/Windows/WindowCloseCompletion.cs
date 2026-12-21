namespace AppShell.Avalonia.Navigation.Windows;

using System.Diagnostics;
using global::Avalonia;
using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Session;

internal sealed class WindowCloseCompletion
{
    private static readonly AttachedProperty<WindowCloseCompletion?> _completionProperty =
        AvaloniaProperty.RegisterAttached<Window, WindowCloseCompletion?>("ShellCloseCompletion",
            typeof(WindowCloseCompletion));

    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Task Task => _completion.Task;

    internal static WindowCloseCompletion? Get(Window window) => window.GetValue(_completionProperty);

    internal void Attach(Window window) => window.SetValue(_completionProperty, this);

    internal async Task ReleaseAsync(AppShellSession? session, AsyncServiceScope? scope = null)
    {
        try
        {
            try
            {
                if (session is not null)
                {
                    await session.DisposeForWindowAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                if (scope is { } ownedScope)
                {
                    await ownedScope.DisposeAsync().ConfigureAwait(false);
                }
            }

            _completion.SetResult();
        }
        catch (Exception exception)
        {
            _completion.SetException(exception);
            // Legacy callers may never await the close task. Trace still receives the failure.
            _ = _completion.Task.Exception;
            Trace.TraceError(exception.ToString());
        }
    }
}
