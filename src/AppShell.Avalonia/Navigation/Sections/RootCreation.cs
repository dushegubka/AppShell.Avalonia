namespace AppShell.Avalonia.Navigation.Sections;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class RootCreation
{
    public RootCreation(ShellPageRequest request, Session.NavigationAttachment attachment, CancellationToken owner)
    {
        Owner = owner;
        Request = request;
        Attachment = attachment;
        Cancellation = CancellationTokenSource.CreateLinkedTokenSource(attachment.Token);
        Token = Cancellation.Token;
    }

    public CancellationToken Owner { get; }
    internal List<Session.WindowWait>? Waits { get; set; }
    public ShellPageRequest Request { get; }
    public Session.NavigationAttachment Attachment { get; }
    public CancellationTokenSource Cancellation { get; }
    public CancellationToken Token { get; }

    public TaskCompletionSource<NavigationResult> Completion { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
