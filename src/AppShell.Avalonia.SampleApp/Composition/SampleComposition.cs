namespace AppShell.Avalonia.SampleApp.Composition;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.SampleApp.Services.Meetings;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;
using global::AppShell.Avalonia.SampleApp.Views;
using global::AppShell.Avalonia.SampleApp.Views.Meetings;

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
            .AddAppShellLinks(TravelWorkflow.RegisterLinks)
            .AddScoped<IParticipantDirectory, SampleParticipantDirectory>()
            .AddScoped<MeetingParticipantPicker>()
            .AddScoped<IMeetingParticipantPicker>(static services =>
                services.GetRequiredService<MeetingParticipantPicker>())
            .AddScoped<IAppShellNavigation>(static services =>
                services.GetRequiredService<AppShellSession>().Navigation)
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
