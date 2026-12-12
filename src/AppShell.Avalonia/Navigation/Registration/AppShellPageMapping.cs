namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;

internal sealed class AppShellPageMapping
{
    public AppShellPageMapping(Type viewModelType, Type pageType, Func<object, Page>? fromInstance)
    {
        ViewModelType = viewModelType;
        PageType = pageType;
        FromInstance = fromInstance;
    }

    public Type ViewModelType { get; }
    public Type PageType { get; }
    public Func<object, Page>? FromInstance { get; }
    public Func<IServiceProvider, object, Page>? FromScopedInstance { get; init; }
    public object? Target { get; init; }
    public bool RequiresResultContext { get; init; }
}
