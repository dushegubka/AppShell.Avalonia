namespace AppShell.Avalonia.Meridian.Composition;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.ViewModels;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;
using global::AppShell.Avalonia.Meridian.ViewModels.Apron;
using global::AppShell.Avalonia.Meridian.ViewModels.Timeline;
using global::AppShell.Avalonia.Meridian.Views;

public static class MeridianComposition
{
    public static ServiceProvider Create()
    {
        var board = new DispatchBoard();
        return new ServiceCollection()
            .AddAppShell(shell => shell.AddLinks(links =>
            {
                links.Intercept = (match, _) =>
                {
                    var invalid = ReferenceEquals(match.Target, AppShellPages.Dossier) &&
                                  (match.Input is not int id || (uint)id >= board.Snapshot.Flights.Count);
                    return ValueTask.FromResult(invalid ? DeepLinkDecision.Reject : DeepLinkDecision.Allow);
                };
            }))
            .AddSingleton(board)
            .AddSingleton(TimeProvider.System)
            .AddSingleton<TrafficClock>()
            .AddScoped<FocusViewModel>()
            .AddScoped<CatalogViewModel>()
            .AddScoped<ApronViewModel>()
            .AddScoped<TimelineViewModel>()
            .AddScoped<WorkspaceViewModel>()
            .AddScoped<MainWindow>()
            .BuildServiceProvider(validateScopes: true);
    }
}
