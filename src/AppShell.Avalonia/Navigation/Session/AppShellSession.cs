namespace AppShell.Avalonia.Navigation.Session;

using global::AppShell.Avalonia.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Contracts;
using Events;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Lifetime of one application window. Use INavigator for navigation in the current region.</summary>
/// <remarks>The built-in DI registration lends the window context to page, group and overlay scopes.
/// Disposing a borrowed session never closes the window. Only the owning window scope ends its lifetime.</remarks>
public sealed class AppShellSession : IAsyncDisposable
{
    // Only a child scope needs to detach its own listeners while the window stays alive.
    private readonly Lock? _childScopeLock;
    private bool _released;
    private EventHandler<Exception>? _cleanupHandlers;

    internal NavigationContext Context { get; }

    internal AppShellSession(NavigationContext window)
    {
        Context = window;
        _childScopeLock = new Lock();
    }

    public AppShellSession() : this(TimeProvider.System)
    {
    }

    public AppShellSession(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        Context = new NavigationContext(timeProvider);
    }

    public INavigator Navigation => Context.Navigation;
    public INavigationEvents NavigationEvents => Context.NavigationEvents;
    public IDialogService Dialogs => Context.Overlays;
    public IModalService Modals => Context.Overlays;

    /// <summary>Default presentations for nested forms in this window and its regions.</summary>
    public FormPresentations Forms => Context.Forms;

    public IBottomSheetService BottomSheets => Context.Overlays;
    public IPopupService Popups => Context.Overlays;
    public IToastService Toasts => Context.Overlays;

    /// <summary>Maximum requests waiting for this stack, excluding the current transition.
    /// The default is 64. Zero allows only immediate dispatch. Overflow returns NavigationResult.QueueFull.</summary>
    public int MaxPendingNavigations
    {
        get => Context.Queue.Limit;
        init => Context.Queue.Limit = value;
    }

    /// <summary>Fallback for Modals and nested forms. Defaults to a dialog. Explicit choices and
    /// per-pair presentation rules take precedence. Dialogs and BottomSheets stay fixed.</summary>
    public ModalPresentation DefaultModalPresentation
    {
        get => Context.WindowSession.DefaultModalPresentation;
        init => Context.DefaultModalPresentation = value;
    }

    public TimeSpan DefaultToastDuration
    {
        get => Context.DefaultToastDuration;
        init => Context.DefaultToastDuration = value;
    }

    /// <summary>Borrowed services for unscoped pages. Closing the session drops the reference without disposing the provider.</summary>
    public IServiceProvider? PageServices
    {
        get => Context.PageServices;
        init => Context.PageServices = value;
    }

    /// <summary>Borrowed factory for page scopes. The session releases the scopes it creates and clears this reference on close.</summary>
    public IServiceScopeFactory? PageScopeFactory
    {
        get => Context.PageScopeFactory;
        init => Context.PageScopeFactory = value;
    }

    public event EventHandler<Exception>? PageCleanupFailed
    {
        add
        {
            if (_childScopeLock is null)
            {
                Context.PageCleanupFailed += value;
                return;
            }

            lock (_childScopeLock)
            {
                ObjectDisposedException.ThrowIf(_released, this);
                if (_cleanupHandlers is null && value is not null)
                {
                    Context.PageCleanupFailed += ForwardCleanupFailure;
                }

                _cleanupHandlers += value;
            }
        }
        remove
        {
            if (_childScopeLock is null)
            {
                Context.PageCleanupFailed -= value;
                return;
            }

            lock (_childScopeLock)
            {
                _cleanupHandlers -= value;
                if (_cleanupHandlers is null)
                {
                    Context.PageCleanupFailed -= ForwardCleanupFailure;
                }
            }
        }
    }

    private void ForwardCleanupFailure(object? sender, Exception error) =>
        ObserverDelivery.Notify(Volatile.Read(ref _cleanupHandlers), sender, error);

    public Task WhenPagesReleasedAsync() => Context.WhenPagesReleasedAsync();

    /// <summary>Ends pending navigation and waits for owned resources and event handlers to finish.
    /// A borrowed session releases only its own cleanup subscriptions.</summary>
    /// <remarks>Queued transitions return HostUnavailable. A native navigation check that already started
    /// can finish later. A late approval cannot commit a cancelled Back or reset.</remarks>
    public ValueTask DisposeAsync()
    {
        if (_childScopeLock is null)
        {
            return Context.DisposeAsync();
        }

        lock (_childScopeLock)
        {
            _released = true;
            if (_cleanupHandlers is not null)
            {
                Context.PageCleanupFailed -= ForwardCleanupFailure;
                _cleanupHandlers = null;
            }
        }

        return ValueTask.CompletedTask;
    }
}
