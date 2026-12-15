namespace AppShell.Avalonia.Atlas.Verification;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Atlas.ViewModels;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;
using global::AppShell.Avalonia.Atlas.ViewModels.Radio;
using global::AppShell.Avalonia.Atlas.Views;
using global::AppShell.Avalonia.Navigation.Contracts;

internal static class AtlasVerification
{
    private const string Failed = "Atlas could not open a task from a field message.";

    public static async Task RunAsync(MainWindow window)
    {
        var model = (WorkspaceViewModel)window.DataContext!;
        var signal = model.Expedition.Signals[0];
        await model.Inbox.Open(signal);
        window.UpdateLayout();
        var shell = window.GetVisualDescendants().OfType<AppShell>().Single();
        var navigation = shell.ShellNavigation;
        var originalSection = navigation.Current.Section;
        var reader = window.GetVisualDescendants().OfType<ContentPage>()
            .Select(page => page.DataContext).OfType<SignalViewModel>().Single();
        await reader.OpenMission();
        window.UpdateLayout();
        if (navigation.Current.Section == originalSection || !window.GetVisualDescendants().OfType<ContentPage>()
                .Any(page => page.DataContext is MissionViewModel detail && detail.Mission.Id == signal.MissionId) ||
            await navigation.GoBackAsync() != NavigationResult.Completed ||
            await navigation.GoBackAsync() != NavigationResult.Completed ||
            navigation.Current.Section != originalSection)
        {
            throw new InvalidOperationException(Failed);
        }

        window.UpdateLayout();
        if (!window.GetVisualDescendants().OfType<ContentPage>().Any(page => ReferenceEquals(page.DataContext, reader)))
        {
            throw new InvalidOperationException(Failed);
        }
    }
}
