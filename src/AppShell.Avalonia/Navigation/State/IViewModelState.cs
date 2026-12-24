namespace AppShell.Avalonia.Navigation.State;

internal interface IViewModelState
{
    object? Capture(object viewModel);
    StateValue<T> Encode<T>(object? state, IStateCodec<T> codec);
    object? Decode<T>(StateValue<T> state, IStateCodec<T> codec);
    void Restore(object viewModel, object? state);
}
