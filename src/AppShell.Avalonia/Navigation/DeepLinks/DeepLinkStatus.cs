namespace AppShell.Avalonia.Navigation.DeepLinks;

public enum DeepLinkStatus
{
    Opened,
    NotFound,
    InvalidParameters,
    Rejected,
    RedirectLoop,
    ResultTypeMismatch,
    Unavailable,

    /// <summary>The destination ignored a duplicate while an earlier opening was still pending.</summary>
    Ignored
}
