namespace AppShell.Avalonia.Navigation.Sections;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class RootCreation
{
    public RootCreation(ShellPageRequest request, CancellationTokenSource attachment)
    {
        Request = request;
        Attachment = attachment;
        Cancellation = CancellationTokenSource.CreateLinkedTokenSource(attachment.Token);
        Token = Cancellation.Token;
    }

    public ShellPageRequest Request { get; }
    public CancellationTokenSource Attachment { get; }
    public CancellationTokenSource Cancellation { get; }
    public CancellationToken Token { get; }

    public TaskCompletionSource<NavigationResult> Completion { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
