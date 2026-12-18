namespace AppShell.Avalonia.Navigation.Sections;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class RootCreation
{
    public RootCreation(ShellPageRequest request, Session.NavigationAttachment attachment)
    {
        Request = request;
        Attachment = attachment;
        Cancellation = CancellationTokenSource.CreateLinkedTokenSource(attachment.Token);
        Token = Cancellation.Token;
    }

    public ShellPageRequest Request { get; }
    public Session.NavigationAttachment Attachment { get; }
    public CancellationTokenSource Cancellation { get; }
    public CancellationToken Token { get; }

    public TaskCompletionSource<NavigationResult> Completion { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
