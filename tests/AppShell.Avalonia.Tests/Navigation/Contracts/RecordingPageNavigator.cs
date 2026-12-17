namespace AppShell.Avalonia.Tests.Navigation.Contracts;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class RecordingPageNavigator : IPageNavigator
{
    internal Task<NavigationResult> Outcome { get; } = Task.FromResult(NavigationResult.QueueFull);

    internal List<(PageOperation Operation, object Target, object? Input, PageOptions? Options, CancellationToken Token
        )> Calls { get; } = [];

    Task<NavigationResult> IPageNavigator.NavigateAsync(PageOperation operation, ShellPageRequest page,
        CancellationToken cancellationToken)
    {
        Calls.Add((operation, page, null, page.Options, cancellationToken));
        return Outcome;
    }

    Task<NavigationResult> IPageNavigator.NavigateAsync(PageOperation operation, ShellPageTarget target,
        PageOptions? options, CancellationToken cancellationToken)
    {
        Calls.Add((operation, target, null, options, cancellationToken));
        return Outcome;
    }

    Task<NavigationResult> IPageNavigator.NavigateAsync<TInput>(PageOperation operation, ShellPageTarget<TInput> target,
        TInput input, PageOptions? options, CancellationToken cancellationToken)
    {
        Calls.Add((operation, target, input, options, cancellationToken));
        return Outcome;
    }
}
