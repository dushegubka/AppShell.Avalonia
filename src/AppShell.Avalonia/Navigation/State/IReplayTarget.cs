namespace AppShell.Avalonia.Navigation.State;

using Pages;
using Regions;

internal interface IReplayTarget
{
    PagePersistence? Persistence { get; }
    ShellPageRequest? Prepare(NavigationRegion navigation, object? context, PageOptions? options);
    StateValue<T>? EncodeInput<T>(object? context, IStateCodec<T> codec);
    object? DecodeInput<T>(StateValue<T>? input, IStateCodec<T> codec);
}
