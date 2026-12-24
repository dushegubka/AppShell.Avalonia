namespace AppShell.Avalonia.Navigation.State;

/// <summary>Extra state of a page ViewModel, independent of its opening input.
/// Capture runs on the UI thread and must return detached data suitable for encoding on a worker.
/// Restore runs on a newly created ViewModel before navigation.</summary>
public interface IRestorable<TState>
{
    TState Capture();
    void Restore(TState state);
}
