namespace AppShell.Avalonia.SampleApp.Composition;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Navigation.Session;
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
            .AddAppShell(shell => shell.AddGroupState<Itinerary>().AddLinks(TravelWorkflow.RegisterLinks))
            .AddScoped<IParticipantDirectory, SampleParticipantDirectory>()
            .AddScoped<MeetingParticipantPicker>()
            .AddScoped<IMeetingParticipantPicker>(static services =>
                services.GetRequiredService<MeetingParticipantPicker>())
            .AddScoped<DocumentWorkflow>()
            .AddScoped<TravelWorkflow>()
            .AddScoped<DeliveryAddressDemo>()
            .AddScoped(static services => new MainWindow(
                services.GetRequiredService<AppShellSession>(), services.GetRequiredService<DocumentWorkflow>(),
                travel: services.GetRequiredService<TravelWorkflow>(),
                delivery: services.GetRequiredService<DeliveryAddressDemo>()))
            .BuildServiceProvider(validateScopes: true);
    }

    internal static AppShellSession CreateSession(IServiceScopeFactory? pageScopeFactory = null) => new()
    {
        PageScopeFactory = pageScopeFactory,
        DefaultModalPresentation =
            new ModalPresentation.Adaptive(700, ModalPlacement.BottomSheet, ModalPlacement.Dialog),
        DefaultToastDuration = TimeSpan.FromSeconds(6)
    };

    public SampleWindowScope CreateWindow()
    {
        var scope = _services.CreateAsyncScope();
        return new SampleWindowScope(scope, scope.ServiceProvider.GetRequiredService<MainWindow>());
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
