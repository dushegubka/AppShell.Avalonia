namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation.Groups;

internal sealed class GroupStepViewModel : IDisposable
{
    public GroupStepViewModel(ShellGroupState<SharedDraft> draft)
    {
        Draft = draft.Value;
    }

    public SharedDraft Draft { get; }
    public bool Disposed { get; private set; }
    public void Dispose() => Disposed = true;
}
