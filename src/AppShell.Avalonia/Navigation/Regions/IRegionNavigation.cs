namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Session;
using Pages;
using Registration;
using Results;

/// <summary>Targets the stack that owns a page, independently of which region currently handles Back.</summary>
public interface IRegionNavigation
{
    /// <summary>The local session exposes this stack's events and optional overlay services.</summary>
    AppShellSession Session { get; }

    /// <summary>The parent stack, or null for a window root or a region that has not attached yet.</summary>
    IRegionNavigation? Parent { get; }

    /// <summary>The window navigator once attached. An unattached region initially points to itself.</summary>
    IRegionNavigation Root { get; }

    NavigationSnapshot Current { get; }
    bool CanGoBack { get; }
    Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="IAppShellStackNavigation.ReplaceStackAsync"/>
    Task<NavigationResult> ReplaceStackAsync(ShellPageRequest page, CancellationToken cancellationToken = default);

    Task<NavigationResult> PushAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="IAppShellViewModelNavigation.ReplaceStackAsync{TInput}"/>
    Task<NavigationResult> ReplaceStackAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default);

    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, ShellPageOptions? options = null, CancellationToken cancellationToken = default);

    Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default);
}
