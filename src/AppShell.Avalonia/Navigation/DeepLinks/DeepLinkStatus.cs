namespace AppShell.Avalonia.Navigation.DeepLinks;

public enum DeepLinkStatus
{
    /// <summary>No outcome has been assigned. A default value is never a successful opening.</summary>
    Unspecified = 0,

    Opened = 8,
    NotFound = 1,
    InvalidParameters = 2,
    Rejected = 3,
    RedirectLoop = 4,
    ResultTypeMismatch = 5,
    Unavailable = 6,

    /// <summary>The destination ignored a duplicate while an earlier opening was still pending.</summary>
    Ignored = 7
}
