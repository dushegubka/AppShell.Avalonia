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
    private const string DraftText = "Existing project draft";
    private readonly IAppShellNavigation _navigation;
    private readonly IDialogService _dialogs;
    private readonly IAppShellViewModelNavigation? _viewModelNavigation;
    private readonly DocumentEditor _draft = new() { Text = DraftText };

    public DocumentWorkflow(IAppShellNavigation navigation, IDialogService dialogs,
        IAppShellViewModelNavigation? viewModelNavigation = null)
    {
        _navigation = navigation;
        _dialogs = dialogs;
        _viewModelNavigation = viewModelNavigation;
    }

    public bool CanOpenMappedEditor => _viewModelNavigation is not null;

    public Task<NavigationResult> OpenNewEditorAsync() =>
        _viewModelNavigation?.PushViewModelAsync<DocumentEditor>() ?? Task.FromResult(NavigationResult.HostUnavailable);

    public Task<NavigationResult> OpenDraftAsync() =>
        _viewModelNavigation?.PushViewModelAsync(_draft) ?? Task.FromResult(NavigationResult.HostUnavailable);

    public Task<NavigationResult> OpenAsync() => _navigation.PushAsync(new ShellPageRequest(_ =>
    {
        var editor = new DocumentEditor();
        return ValueTask.FromResult(new ShellPageContent(editor, DocumentTitle, CanLeaveAsync: async cancellationToken =>
            !editor.IsDirty || await _dialogs.ConfirmAsync(DiscardPrompt, cancellationToken)));
    }));
}
