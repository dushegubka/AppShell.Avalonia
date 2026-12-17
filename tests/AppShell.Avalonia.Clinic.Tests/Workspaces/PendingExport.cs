namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using global::AppShell.Avalonia.Clinic.Presentation;
using global::AppShell.Avalonia.Clinic.Records;

internal sealed class PendingExport : IExport
{
    internal TaskCompletionSource Open { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Pick { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal bool Written { get; private set; }

    public async Task<bool> SaveAsync(Patient person, Entry document, CancellationToken token)
    {
        Open.TrySetResult();
        await Pick.Task.WaitAsync(TimeSpan.FromSeconds(4), token);
        token.ThrowIfCancellationRequested();
        Written = true;
        return true;
    }
}
