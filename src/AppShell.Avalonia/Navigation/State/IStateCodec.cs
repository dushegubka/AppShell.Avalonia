namespace AppShell.Avalonia.Navigation.State;

/// <summary>Converts explicitly registered data to the application's storage format.
/// Calls run outside the UI thread, sequentially within a capture or restore.</summary>
public interface IStateCodec<TPayload>
{
    TPayload Encode<T>(T value);
    T Decode<T>(TPayload data);
}
