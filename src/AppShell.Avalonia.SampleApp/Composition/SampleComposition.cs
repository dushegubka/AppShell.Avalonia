namespace AppShell.Avalonia.SampleApp.Composition;

using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.Services.Meetings;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::AppShell.Avalonia.SampleApp.Views;
using global::AppShell.Avalonia.SampleApp.Views.Meetings;
using Microsoft.Extensions.DependencyInjection;

internal sealed class SampleComposition : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    public SampleComposition()
    {
        _services = new ServiceCollection()
            .AddScoped(static services => CreateSession(services.GetRequiredService<IServiceScopeFactory>()))
            .AddAppShellPages()
            .AddAppShellGroupState<Itinerary>()
            .AddAppShellOverlays()
            .AddScoped<IParticipantDirectory, SampleParticipantDirectory>()
            .AddScoped<MeetingParticipantPicker>()
            .AddScoped<IMeetingParticipantPicker>(static services => services.GetRequiredService<MeetingParticipantPicker>())
            .AddScoped<IAppShellNavigation>(static services => services.GetRequiredService<AppShellSession>().Navigation)
            .AddScoped<IDialogService>(static services => services.GetRequiredService<AppShellSession>().Dialogs)
            .AddScoped(static services => new DocumentWorkflow(
                services.GetRequiredService<IAppShellNavigation>(), services.GetRequiredService<IDialogService>(),
                services.GetRequiredService<IAppShellViewModelNavigation>()))
            .AddScoped<TravelWorkflow>()
            .AddScoped(static services =>
            {
                var session = services.GetRequiredService<AppShellSession>();
                return new DeliveryAddressDemo(session.Modals, session.Popups, session.Toasts);
            })
            .AddScoped(static services => new MainWindow(
                services.GetRequiredService<AppShellSession>(), services.GetRequiredService<DocumentWorkflow>(),
                travel: services.GetRequiredService<TravelWorkflow>(),
                delivery: services.GetRequiredService<DeliveryAddressDemo>()))
            .BuildServiceProvider(validateScopes: true);
    }

    internal static AppShellSession CreateSession(IServiceScopeFactory? pageScopeFactory = null) => new()
    {
        PageScopeFactory = pageScopeFactory,
        DefaultToastDuration = TimeSpan.FromSeconds(6)
    };

    public SampleWindowScope CreateWindow()
    {
        var scope = _services.CreateAsyncScope();
        return new SampleWindowScope(scope, scope.ServiceProvider.GetRequiredService<MainWindow>());
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}

internal sealed class SampleWindowScope : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    public SampleWindowScope(AsyncServiceScope scope, MainWindow window)
    {
        _scope = scope;
        Window = window;
    }

    public MainWindow Window { get; }
    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}
