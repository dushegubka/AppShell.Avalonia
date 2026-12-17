namespace AppShell.Avalonia.Navigation.Contracts;

public enum NavigationResult
{
    Completed,
    Rejected,
    NoHistory,
    UnknownSection,
    HostUnavailable,
    UnknownPage,
    InputRequired,

    /// <summary>The stack has reached its limit of waiting requests. The new request was not started.</summary>
    QueueFull
}
