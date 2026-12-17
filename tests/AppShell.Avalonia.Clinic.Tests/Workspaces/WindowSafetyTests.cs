namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.ViewModels.Forms;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Clinic.Views;
using global::AppShell.Avalonia.Clinic.Views.Forms;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class WindowSafetyTests
{
    [AvaloniaFact]
    public async Task Reassignment_ClosesFormAndRemovesAccessInOtherWindow()
    {
        // Arrange
        var clinic = new ClinicStore();
        var workspace = new Workspace(clinic, Role.Psychiatrist, null);
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            var open = model.ActCommand.ExecuteAsync(Step.Refer);
            Dispatcher.UIThread.RunJobs();
            var form = window.GetVisualDescendants().OfType<ActionView>().Single();
            ((ActionForm)form.DataContext!).Note = "До перевода";

            // Act
            clinic.Submit(Role.Head, new Request(3, 0, Step.Transfer, "Перевод") { Number = 15 });
            await open.WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Assert
            model.Person.Should().BeNull();
            model.History.Items.Should().BeEmpty();
            window.GetVisualDescendants().OfType<ActionView>().Should().BeEmpty();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task RosterChange_UpdatesAnOpenSecondWindow()
    {
        // Arrange
        var clinic = new ClinicStore();
        await using var desk = new Workspace(clinic, Role.Head, null);
        using var list = new WorkListViewModel(desk.Model, Module.Team);
        list.Refresh();
        var row = list.Items[0];

        // Act
        clinic.Team.ToggleLeave(Role.Head, row.Id);

        // Assert
        list.Items[0].Badge.Should().NotBe(row.Badge);
    }
}
