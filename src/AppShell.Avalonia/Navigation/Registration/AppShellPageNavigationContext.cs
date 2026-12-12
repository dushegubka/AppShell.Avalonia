namespace AppShell.Avalonia.Navigation.Registration;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;

internal sealed class AppShellPageNavigationContext
{
    private const string MissingData =
        "The page must be opened through its generated target to receive navigation data.";

    public IAppShellViewModelNavigation? Navigation { get; set; }
    public object? Data { get; set; }
    public ShellPageGroup? Group { get; set; }

    public TContext GetData<TContext>() where TContext : class =>
        Data as TContext ?? throw new InvalidOperationException(MissingData);
}
