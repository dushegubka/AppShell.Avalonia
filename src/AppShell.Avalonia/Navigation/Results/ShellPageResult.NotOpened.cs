namespace AppShell.Avalonia.Navigation.Results;

using global::AppShell.Avalonia.Navigation.Contracts;

public abstract partial record ShellPageResult<TResult>
{
    public sealed record NotOpened(NavigationResult Reason) : ShellPageResult<TResult>;
}
