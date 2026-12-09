namespace AppShell.Avalonia.SampleApp;

public sealed record SampleDetails(string Title, string Body);

internal sealed class SampleNavigationViewModel
{
    private const string DocumentTitle = "Project notes";
    private const string DocumentBody = "Switch to Settings and back to keep this document open.";
    private const string AppearanceTitle = "Appearance";
    private const string AppearanceBody = "Resize the window to move the navigation between the bottom and the left edge.";
    private readonly IAppShellNavigation _navigation;

    public SampleNavigationViewModel(IAppShellNavigation navigation)
    {
        _navigation = navigation;
    }

    public Task<NavigationResult> OpenDocumentAsync() => OpenAsync(DocumentTitle, DocumentBody);
    public Task<NavigationResult> OpenAppearanceAsync() => OpenAsync(AppearanceTitle, AppearanceBody);

    private Task<NavigationResult> OpenAsync(string title, string body) =>
        _navigation.PushAsync(new ShellPageRequest(new SampleDetails(title, body), title));
}
