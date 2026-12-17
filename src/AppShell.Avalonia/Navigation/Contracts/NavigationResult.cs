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
    QueueFull,

    /// <summary>A pending request matched the key and the caller chose Ignore. No new transition ran.</summary>
    Ignored
}
