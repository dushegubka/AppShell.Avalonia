namespace AppShell.Avalonia.SampleApp.Verification;

using System.Text.Json;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.SampleApp.Composition;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Mail;

internal static class RestorationVerification
{
    private const string Draft = "Unsent draft";
    private const string Failure = "Expected the draft and the named reader in the new window.";

    internal static void Run(SampleComposition composition)
    {
        var before = composition.CreateWindow();
        var after = composition.CreateWindow();
        try
        {
            before.Window.Show();
            after.Window.Show();
            var documents = before.Window.ShellControl.SelectedSection!;
            documents.PageTransition = null;
            var navigation = before.Window.Session.Navigation;
            SampleVerification.Complete(navigation.PushAsync(AppShellPages.RegisteredEditor));
            var editor = (DocumentEditorViewModel)documents.CurrentPage!.DataContext!;
            editor.Text = Draft;
            SampleVerification.Complete(navigation.SelectSectionAsync(new ShellSectionId("inbox")));
            before.Window.UpdateLayout();
            var inbox = (InboxViewModel)before.Window.ShellControl.SelectedSection!.CurrentPage!.DataContext!;
            var opening = inbox.OpenFirst();
            SampleVerification.WaitUntil(() => opening.IsCompletedSuccessfully, Failure);

            var codec = new WorkspaceCodec();
            var state = SampleVerification.Complete(before.Window.Session.CaptureAsync(codec));
            var bytes = JsonSerializer.SerializeToUtf8Bytes(state, WorkspaceJson.Default.Snapshot);
            var saved = JsonSerializer.Deserialize(bytes, WorkspaceJson.Default.Snapshot)!;
            var result = SampleVerification.Complete(after.Window.Session.RestoreAsync(saved, codec));
            SampleVerification.Require(result.Status == NavigationResult.Completed && result.HasChanges, Failure);
            var shell = after.Window.ShellControl;
            var restored = (InboxViewModel)shell.SelectedSection!.CurrentPage!.DataContext!;
            SampleVerification.Require(restored.Reader.CanGoBack, Failure);
            SampleVerification.Complete(
                after.Window.Session.Navigation.SelectSectionAsync(new ShellSectionId("documents")));
            SampleVerification.Require(
                shell.SelectedSection!.CurrentPage!.DataContext is DocumentEditorViewModel { Text: Draft },
                Failure);
        }
        finally
        {
            before.Window.Close();
            after.Window.Close();
            var close = Task.WhenAll(before.DisposeAsync().AsTask(), after.DisposeAsync().AsTask());
            SampleVerification.WaitUntil(() => close.IsCompletedSuccessfully, Failure);
        }
    }
}
