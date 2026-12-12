namespace AppShell.Avalonia.Navigation.Links;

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
