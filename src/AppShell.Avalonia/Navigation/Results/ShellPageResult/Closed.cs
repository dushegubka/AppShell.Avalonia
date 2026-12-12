namespace AppShell.Avalonia.Navigation;

public abstract partial record ShellPageResult<TResult>
{
    public sealed record Closed(ShellPageDismissal Reason) : ShellPageResult<TResult>;
}
