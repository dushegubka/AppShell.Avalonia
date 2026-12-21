namespace AppShell.Avalonia.Navigation.Contracts;

using global::Avalonia.Controls;
using DeepLinks;
using Events;
using Lifetimes;
using Pages;
using Sections;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Navigation and presentations for the owning window or the current nested stack.</summary>
public interface INavigator : IBackNavigator, IPageNavigator, IPageResultNavigator
{
    /// <summary>The containing navigator, or null at the window root and before region attachment.</summary>
    INavigator? Parent { get; }

    /// <summary>The owning window, or null until the region has an owner. A window returns itself.</summary>
    INavigator? Root { get; }

    NavigationSnapshot Current { get; }

    /// <summary>Whether Forward is available in this stack. Independent of other regions.</summary>
    bool CanGoForward => Current.CanGoForward;

    /// <summary>Reopen the nearest typed page removed by Back with a fresh lifetime.
    /// Returns NoHistory if disabled or empty. A rejected or cancelled opening does not consume history.</summary>
    Task<NavigationResult> GoForwardAsync(CancellationToken cancellationToken = default) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<NavigationResult>(cancellationToken)
            : Task.FromResult(NavigationResult.NoHistory);

    bool IBackNavigator.CanGoBack => Current.CanGoBack;

    /// <summary>Reports a committed snapshot on the UI thread. Observer failures are isolated
    /// and do not change the result of a transition. During disposal or recovery from a failed stack
    /// replacement, the first failure is also reported through the existing cleanup path.</summary>
    event EventHandler<NavigationSnapshot>? Changed;

    INavigationEvents NavigationEvents { get; }
    ShellDeepLinks Links { get; }

    /// <summary>The overlay owner of this stack. The public service properties remain available to XAML.</summary>
    protected internal IOverlayServices Overlays { get; }

    IDialogService Dialogs => Overlays.Dialogs;
    IModalService Modals => Overlays.Modals;
    IBottomSheetService BottomSheets => Overlays.BottomSheets;
    IPopupService Popups => Overlays.Popups;
    IToastService Toasts => Overlays.Toasts;

    /// <summary>Section operations always belong to the owning window, including its leave guards.</summary>
    Task<NavigationResult> SelectSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);

    Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);

    /// <summary>Returns the active page's scope, or null when the stack has no active page.</summary>
    /// <remarks>Each page instance has its own scope. Removing the page ends its overlay lifetime.</remarks>
    Task<ShellPageScope?> GetCurrentPageScopeAsync(CancellationToken cancellationToken = default);

    /// <summary>Return to a retained page in this stack. Stale or foreign scopes yield UnknownPage.</summary>
    Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default);

    Task<NavigationResult> PushAsync<TPage>(PageOptions? options = null, CancellationToken cancellationToken = default)
        where TPage : Page;

    Task<NavigationResult> PushViewModelAsync<TModel>(PageOptions? options = null,
        CancellationToken cancellationToken = default) where TModel : class;

    /// <summary>Display an existing model. Its lifetime remains with the caller. Use PushAsync for generated addresses.</summary>
    Task<NavigationResult> PushViewModelAsync(object viewModel, PageOptions? options = null,
        string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null,
        CancellationToken cancellationToken = default);
}
