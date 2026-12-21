namespace AppShell.Avalonia.Navigation.Contracts;

public enum NavigationResult
{
    /// <summary>No outcome has been assigned. A default value is never a successful opening.</summary>
    Unspecified = 0,

    Completed = 9,
    Rejected = 1,
    NoHistory = 2,
    UnknownSection = 3,
    HostUnavailable = 4,
    UnknownPage = 5,
    InputRequired = 6,

    /// <summary>The stack reached its waiting limit or has at least 64 unfinished cleanup operations.
    /// No new page was created. Back and shutdown remain available during cleanup.</summary>
    QueueFull = 7,

    /// <summary>A pending request matched the key and the caller chose Ignore. No new transition ran.</summary>
    Ignored = 8
}
