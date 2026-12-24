namespace AppShell.Avalonia.Navigation.Registration;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Groups;

/// <summary>Identifies the window and local navigator for a page, group or overlay scope.</summary>
internal sealed class NavigationScopeContext
{
    private const string MissingData =
        "The page must be opened through its generated target to receive navigation data.";

    private const string MissingOverlayContext =
        "Open the view through its registered AppShell overlay target to supply its input.";

    private ConditionalWeakTable<AppShellPageMapping, object>? _borrowedViewModels;
    private object? _restorableViewModel;

    // A region can detach before its page scope releases the last deferred dependency.
    public NavigationContext? Window { get; private set; }

    public NavigationContext? Owner
    {
        get;
        set
        {
            field = value;
            Window = value?.WindowSession;
        }
    }

    public object? Data { get; set; }
    public ShellPageGroup? Group { get; set; }

    internal void RememberRestorableViewModel(AppShellPageMapping mapping, object viewModel)
    {
        if (Owner is not null)
        {
            _restorableViewModel = viewModel;
            return;
        }

        // A borrowed scope can cache several pages. Keep the actual ViewModel for each keyed registration.
        LazyInitializer.EnsureInitialized(ref _borrowedViewModels).AddOrUpdate(mapping, viewModel);
    }

    internal object? GetRestorableViewModel(AppShellPageMapping mapping) =>
        _borrowedViewModels?.TryGetValue(mapping, out var viewModel) == true ? viewModel : _restorableViewModel;

    internal OverlayContext<TInput, TResult> GetOverlayData<TInput, TResult>() =>
        Data as OverlayContext<TInput, TResult> ?? throw new InvalidOperationException(MissingOverlayContext);

    public TContext GetData<TContext>() where TContext : class =>
        Data as TContext ?? throw new InvalidOperationException(MissingData);
}
