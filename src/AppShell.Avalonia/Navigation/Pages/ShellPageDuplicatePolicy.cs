namespace AppShell.Avalonia.Navigation.Pages;

/// <summary>Controls matching requests only while the original opening is queued or running.</summary>
public enum ShellPageDuplicatePolicy
{
    /// <summary>Queue independently without tracking this request for duplicates. This is the default.</summary>
    Allow,

    /// <summary>
    /// Return NavigationResult.Ignored without waiting for the original request or opening a page.
    /// Calls that request a page result receive NotOpened(Ignored).
    /// </summary>
    Ignore,

    /// <summary>
    /// Wait for the first opening and share its eventual page result. Cancelling a waiting call
    /// cancels only its wait. The original caller's token controls opening.
    /// </summary>
    Join,

    /// <summary>Return NavigationResult.Rejected immediately for a repeat.</summary>
    Reject
}
