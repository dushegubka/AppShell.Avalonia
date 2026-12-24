namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Dialogs;

internal sealed class DocumentWorkflow
{
    private const string DiscardPrompt = "Leave this document with unsaved changes?";
    private const string DraftText = "Existing project draft";
    private readonly INavigator _navigation;
    private readonly IDialogService _dialogs;
    private readonly DocumentEditorViewModel _draft = new() { Text = DraftText };

    public DocumentWorkflow(INavigator navigation, IDialogService dialogs)
    {
        _navigation = navigation;
        _dialogs = dialogs;
    }

    public Task<NavigationResult> OpenNewEditorAsync() =>
        _navigation.PushViewModelAsync<DocumentEditorViewModel>();

    public Task<NavigationResult> OpenDraftAsync() =>
        _navigation.PushViewModelAsync(_draft);

    public Task<NavigationResult> OpenAsync(string title)
    {
        var editor = new DocumentEditorViewModel();
        return _navigation.PushViewModelAsync(editor, title: title,
            canLeave: token => new ValueTask<bool>(CanLeaveAsync(editor, token)));
    }

    private async Task<bool> CanLeaveAsync(DocumentEditorViewModel editor, CancellationToken token) =>
        !editor.IsDirty || await _dialogs.ConfirmAsync(DiscardPrompt, token);
}
