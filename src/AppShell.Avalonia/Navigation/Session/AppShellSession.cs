namespace AppShell.Avalonia.Navigation.Session;

using Microsoft.Extensions.DependencyInjection;
using Contracts;
using Events;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Lifetime of one application window. Use INavigator in page view models.</summary>
public sealed class AppShellSession : IAsyncDisposable
{
    internal NavigationContext Context { get; }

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
        add => Context.PageCleanupFailed += value;
        remove => Context.PageCleanupFailed -= value;
    }

    public Task WhenPagesReleasedAsync() => Context.WhenPagesReleasedAsync();

    /// <summary>Ends pending navigation and waits for owned resources and event handlers to finish.</summary>
    /// <remarks>Queued transitions return HostUnavailable. A native navigation check that already started
    /// can finish later. A late approval cannot commit a cancelled Back or reset.</remarks>
    public ValueTask DisposeAsync() => Context.DisposeAsync();
}
