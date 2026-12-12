namespace AppShell.Avalonia.Navigation.Results;

public abstract partial record ShellPageResult<TResult>
{
    public sealed record Completed(TResult Value) : ShellPageResult<TResult>;
}
