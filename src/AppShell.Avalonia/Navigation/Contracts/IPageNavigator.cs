namespace AppShell.Avalonia.Navigation.Contracts;

using Pages;
using Registration;

/// <summary>Open and replace pages through the PushAsync, ReplaceAsync and ReplaceStackAsync extensions.</summary>
/// <remarks>Import AppShell.Avalonia.Navigation.Contracts when the AppShell generator is disabled.
/// Implement the three overloads explicitly. Consumers choose the operation by method name.</remarks>
public interface IPageNavigator
{
    protected internal Task<NavigationResult> NavigateAsync(
        PageOperation operation, ShellPageRequest page,
        CancellationToken cancellationToken = default);

    protected internal Task<NavigationResult> NavigateAsync(
        PageOperation operation, ShellPageTarget target,
        PageOptions? options = null, CancellationToken cancellationToken = default);

    protected internal Task<NavigationResult> NavigateAsync<TInput>(
        PageOperation operation, ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default);
}
