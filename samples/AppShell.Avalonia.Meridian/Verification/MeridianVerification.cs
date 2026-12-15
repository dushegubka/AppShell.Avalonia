namespace AppShell.Avalonia.Meridian.Verification;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Meridian.ViewModels;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.Planning;
using global::AppShell.Avalonia.Meridian.Views;

internal static class MeridianVerification
{
    private const string Failure = "Meridian navigation or transfer verification failed.";

    internal static async Task RunAsync(MainWindow window)
    {
        var desk = (WorkspaceViewModel)window.DataContext!;
        await desk.OpenActivity();
        await desk.OpenEntry(TrafficSeed.FeaturedId);
        window.UpdateLayout();
        var current = desk.Focus.Current;
        var proposal = desk.Board.Snapshot.Preview(current.Id, Gate.B03, Strategy.Relocate, current.Service);
        if (!window.GetVisualDescendants().OfType<ContentPage>().Any(page => page.DataContext is DossierViewModel) ||
            proposal.Count != 4 || desk.Board.Apply(proposal) != Decision.Accepted ||
            desk.Focus.Current.Gate != Gate.B03 || desk.Board.Undo(proposal) != Decision.Accepted)
        {
            throw new InvalidOperationException(Failure);
        }

        await desk.Back();
    }
}
