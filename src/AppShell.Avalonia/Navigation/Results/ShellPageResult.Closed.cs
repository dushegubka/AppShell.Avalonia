namespace AppShell.Avalonia.Navigation.Results;

public abstract partial record ShellPageResult<TResult>
{
    public sealed record Closed(ShellPageDismissal Reason) : ShellPageResult<TResult>;
}
