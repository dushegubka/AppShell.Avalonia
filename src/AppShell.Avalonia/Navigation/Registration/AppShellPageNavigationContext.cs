namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Groups;

internal sealed class AppShellPageNavigationContext
{
    private const string MissingData =
        "The page must be opened through its generated target to receive navigation data.";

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

    internal object? RestorableModel { get; set; }
    public object? Data { get; set; }
    public ShellPageGroup? Group { get; set; }

    public TContext GetData<TContext>() where TContext : class =>
        Data as TContext ?? throw new InvalidOperationException(MissingData);
}
