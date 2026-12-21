namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

internal sealed class AppShellPageMapping
{
    public AppShellPageMapping(Type viewModelType, ServiceDescriptor defaultPageService,
        Func<object, Page>? fromInstance)
    {
        ViewModelType = viewModelType;
        DefaultPageService = defaultPageService;
        FromInstance = fromInstance;
    }

    public Type ViewModelType { get; }
    public Type PageType => DefaultPageService.ServiceType;
    internal ServiceDescriptor DefaultPageService { get; }
    public Func<object, Page>? FromInstance { get; }
    public Func<IServiceProvider, object, Page>? FromScopedInstance { get; init; }
    public object? Target { get; init; }
    public bool RequiresResultContext { get; init; }
}
