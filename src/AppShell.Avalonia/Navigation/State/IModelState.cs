namespace AppShell.Avalonia.Navigation.State;

internal interface IModelState
{
    object? Capture(object model);
    StateValue<T> Encode<T>(object? state, IStateCodec<T> codec);
    object? Decode<T>(StateValue<T> state, IStateCodec<T> codec);
    void Restore(object model, object? state);
}
