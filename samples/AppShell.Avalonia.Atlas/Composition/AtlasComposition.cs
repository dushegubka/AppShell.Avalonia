namespace AppShell.Avalonia.Atlas.Composition;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Atlas.Fieldwork;
using global::AppShell.Avalonia.Atlas.ViewModels;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;
using global::AppShell.Avalonia.Atlas.ViewModels.Radio;
using global::AppShell.Avalonia.Atlas.Views;

public static class AtlasComposition
{
    public static ServiceProvider Create()
    {
        var expedition = new Expedition();
        return new ServiceCollection()
            .AddAppShell(shell => shell.AddLinks(links =>
            {
                links.Intercept = (match, _) =>
                {
                    var missing = ReferenceEquals(match.Target, AppShellPages.Mission) &&
                                  (match.Input is not int id || expedition.Missions.All(item => item.Id != id));
                    return ValueTask.FromResult(missing ? DeepLinkDecision.Reject : DeepLinkDecision.Allow);
                };
            }))
            .AddSingleton(expedition)
            .AddScoped<BoardViewModel>()
            .AddScoped<InboxViewModel>()
            .AddScoped<WorkspaceViewModel>()
            .AddScoped<MainWindow>()
            .BuildServiceProvider(validateScopes: true);
    }
}
