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

    public TimeSpan DefaultToastDuration
    {
        get => Context.DefaultToastDuration;
        init => Context.DefaultToastDuration = value;
    }

    public IServiceProvider? PageServices
    {
        get => Context.PageServices;
        init => Context.PageServices = value;
    }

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
    public ValueTask DisposeAsync() => Context.DisposeAsync();
}
