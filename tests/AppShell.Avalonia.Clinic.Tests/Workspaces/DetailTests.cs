namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Clinic.ViewModels.Visit;
using global::AppShell.Avalonia.Clinic.Views;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;

public sealed class DetailTests
{
    [Fact]
    public void PeriodFilter_AppliesWithRecordTypeAndResetsBetweenCharts()
    {
        // Arrange
        var clinic = new ClinicStore();
        var history = new HistoryViewModel();
        history.Update(clinic.History(Role.Psychiatrist, 3), true);

        // Act
        history.YearCommand.Execute(2025);
        history.ShowVisitsCommand.Execute(null);

        // Assert
        history.Items.Should().NotBeEmpty().And.OnlyContain(e => e.IsVisit && e.At.Year == 2025);

        // Act
        history.Update(clinic.History(Role.Psychiatrist, 4), true);

        // Assert
        history.Items.Should().HaveCount(50);
        history.Items.Should().OnlyContain(entry => entry.PatientId == 4);
    }

    [AvaloniaFact]
    public async Task Inside_PreservesChartAndTracksRealNavigation()
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            model.Editor.Notes = "Сохранить";
            var previous = model.Navigation.EventCount;

            // Act
            await model.OpenEntryCommand.ExecuteAsync(model.History.Items[0])
                .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            var active = model.Navigation.Chart.Current.CurrentContent;
            await model.OpenCommand.ExecuteAsync(Module.Inside)
                .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

            // Assert
            model.Inside.Should().BeTrue();
            model.Navigation.Chart.Current.CurrentContent.Should().BeSameAs(active);
            model.Navigation.EventCount.Should().BeGreaterThan(previous);
            model.Editor.Notes.Should().Be("Сохранить");
            model.Navigation.Events.Should().NotContain(line => line.Contains("Сохранить"));
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void PdfExport_ValidatesAccessAndKeepsOriginalDocument()
    {
        // Arrange
        var clinic = new ClinicStore();
        var original = clinic.History(Role.Psychiatrist, 3).First();

        // Act
        var denied = clinic.ForPrint(Role.Registrar, 3, original.Revision);
        var allowed = clinic.ForPrint(Role.Psychiatrist, 3, original.Revision);

        // Assert
        denied.Should().BeNull();
        allowed.Should().Be(original);
        clinic.Audit(Role.Security).Should().Contain(entry => entry.Denied);
    }
}
