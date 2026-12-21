namespace AppShell.Avalonia.Navigation.State;

internal sealed class ModelState<TState> : IModelState
{
    public object? Capture(object model) => ((IRestorable<TState>)model).Capture();

    public StateValue<T> Encode<T>(object? state, IStateCodec<T> codec) => new(codec.Encode((TState)state!));

    public object? Decode<T>(StateValue<T> state, IStateCodec<T> codec) => codec.Decode<TState>(state.Value);

    public void Restore(object model, object? state) => ((IRestorable<TState>)model).Restore((TState)state!);
}
