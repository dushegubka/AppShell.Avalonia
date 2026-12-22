namespace AppShell.Avalonia.Dispatch.Operations;

using global::AppShell.Avalonia.Navigation.State;

// All restorable addresses and the optional pinned stop use integer identifiers.
internal sealed class DeskCodec : IStateCodec<int>
{
    public int Encode<T>(T value) => value is int key ? key : throw new NotSupportedException();

    public T Decode<T>(int data) => data is T key ? key : throw new NotSupportedException();
}
