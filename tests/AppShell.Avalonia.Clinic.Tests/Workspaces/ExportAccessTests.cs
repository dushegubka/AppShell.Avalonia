namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.ViewModels.Visit;
using global::Avalonia.Headless.XUnit;

public sealed class ExportAccessTests
{
    [AvaloniaFact]
    public async Task ChangeOfArea_RevokesAnExportWaitingForTheFilePicker()
    {
        // Arrange
        var clinic = new ClinicStore();
        await using var workspace = new Workspace(clinic, Role.Psychiatrist, null);
        var model = workspace.Model;
        var exporter = new PendingExport();
        model.Navigation.Exporter = exporter;
        var doc = new DocumentViewModel(model, model.History.Items[0]);
        var write = doc.ExportCommand.ExecuteAsync(null);
        await exporter.Open.Task.WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

        // Act
        clinic.Submit(Role.Head, new Request(3, 0, Step.Transfer, "Смена участка") { Number = 15 });
        exporter.Pick.TrySetResult();
        await write.WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

        // Assert
        exporter.Written.Should().BeFalse();
    }
}
