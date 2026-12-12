namespace AppShell.Avalonia.Navigation;

public abstract partial record ShellPageResult<TResult>
{
    public sealed record NotOpened(NavigationResult Reason) : ShellPageResult<TResult>;
}
