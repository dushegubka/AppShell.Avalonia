namespace AppShell.Avalonia.Navigation.State;

internal sealed class ViewModelState<TState> : IViewModelState
{
    public object? Capture(object viewModel) => ((IRestorable<TState>)viewModel).Capture();

    public StateValue<T> Encode<T>(object? state, IStateCodec<T> codec) => new(codec.Encode((TState)state!));

    public object? Decode<T>(StateValue<T> state, IStateCodec<T> codec) => codec.Decode<TState>(state.Value);

    public void Restore(object viewModel, object? state) => ((IRestorable<TState>)viewModel).Restore((TState)state!);
}
