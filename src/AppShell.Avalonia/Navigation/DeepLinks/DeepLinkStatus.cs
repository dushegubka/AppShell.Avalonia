namespace AppShell.Avalonia.Navigation.DeepLinks;

public enum DeepLinkStatus
{
    Opened,
    NotFound,
    InvalidParameters,
    Rejected,
    RedirectLoop,
    ResultTypeMismatch,
    Unavailable
}
