namespace AppShell.Avalonia.Navigation.Contracts;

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
