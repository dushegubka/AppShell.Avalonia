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

    private ConditionalWeakTable<AppShellPageMapping, object>? _borrowedModels;
    private object? _restorableModel;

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

    internal void RememberRestorableModel(AppShellPageMapping mapping, object model)
    {
        if (Owner is not null)
        {
            _restorableModel = model;
            return;
        }

        // A borrowed scope can cache several pages. Keep the actual model for each keyed registration.
        LazyInitializer.EnsureInitialized(ref _borrowedModels).AddOrUpdate(mapping, model);
    }

    internal object? GetRestorableModel(AppShellPageMapping mapping) =>
        _borrowedModels?.TryGetValue(mapping, out var model) == true ? model : _restorableModel;

    internal OverlayContext<TInput, TResult> GetOverlayData<TInput, TResult>() =>
        Data as OverlayContext<TInput, TResult> ?? throw new InvalidOperationException(MissingOverlayContext);

    public TContext GetData<TContext>() where TContext : class =>
        Data as TContext ?? throw new InvalidOperationException(MissingData);
}
