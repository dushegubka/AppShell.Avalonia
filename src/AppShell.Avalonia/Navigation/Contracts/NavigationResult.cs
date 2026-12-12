namespace AppShell.Avalonia.Navigation;

public enum NavigationResult
{
    Completed,
    Rejected,
    NoHistory,
    UnknownSection,
    HostUnavailable,
    UnknownPage,
    InputRequired
}
