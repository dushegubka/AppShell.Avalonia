namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class DocumentEditor
{
    private const string InitialText = "Project notes";

    public string Text { get; set; } = InitialText;
    internal bool IsDirty => !string.Equals(Text, InitialText, StringComparison.Ordinal);
}

internal sealed class DocumentWorkflow
{
    private const string DocumentTitle = "Project notes";
    private const string DiscardPrompt = "Leave this document with unsaved changes?";
    private readonly IAppShellNavigation _navigation;
    private readonly IDialogService _dialogs;

    public DocumentWorkflow(IAppShellNavigation navigation, IDialogService dialogs)
    {
        _navigation = navigation;
        _dialogs = dialogs;
    }

    public Task<NavigationResult> OpenAsync() => _navigation.PushAsync(new ShellPageRequest(_ =>
    {
        var editor = new DocumentEditor();
        return ValueTask.FromResult(new ShellPageContent(editor, DocumentTitle, CanLeaveAsync: async cancellationToken =>
            !editor.IsDirty || await _dialogs.ConfirmAsync(DiscardPrompt, cancellationToken)));
    }));
}
