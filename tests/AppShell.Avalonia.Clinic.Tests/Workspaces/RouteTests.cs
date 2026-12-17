namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Composition;
using global::Avalonia.Headless.XUnit;

public sealed class RouteTests
{
    [AvaloniaFact]
    public async Task Handoffs_ReflectActualDecisionsAndKeepTheSourceDocumentOpen()
    {
        // Arrange
        var clinic = new ClinicStore();
        await using var main = new Workspace(clinic, Role.Psychiatrist, null);
        var desk = main.Model;
        desk.Editor.Complaint = "Черновик";

        void Record(Role actor, Step step) =>
            clinic.Submit(actor, new Request(3, clinic.Version(3), step, "Подтверждённое решение")).Success.Should()
                .BeTrue();

        // Act
        Record(Role.Psychiatrist, Step.Refer);
        var psychologist = desk.Route.Assignee;
        Record(Role.Psychologist, Step.Assess);
        var submission = desk.Route.Action;
        Record(Role.Psychiatrist, Step.SubmitBoard);
        var board = desk.Route.Assignee;
        Record(Role.Commission, Step.Establish);

        // Assert
        psychologist.Should().Be(Role.Psychologist);
        submission.Should().Be(Step.SubmitBoard);
        board.Should().Be(Role.Commission);
        desk.Route.Action.Should().Be(Step.Classify);
        desk.Editor.Complaint.Should().Be("Черновик");
    }

    [AvaloniaFact]
    public async Task Decline_LeavesNoGroupOrObservationReminder()
    {
        // Arrange
        var clinic = new ClinicStore();
        await using var main = new Workspace(clinic, Role.Psychiatrist, null);

        // Act
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.SubmitBoard, "Материалы"));
        clinic.Submit(Role.Commission, new Request(3, 1, Step.Decline, "Решение"));

        // Assert
        main.Model.Route.Action.Should().NotBe(Step.Classify);
        clinic.Tasks(Role.Psychiatrist).Should().NotContain(job => job.PatientId == 3 && job.Action == Step.Notice);
    }

    [Fact]
    public void AnonymousReport_ExcludesClinicalText()
    {
        // Arrange
        var store = new ClinicStore();
        var result = store.Read(Role.Psychologist, 5);

        // Act
        var denied = store.Read(Role.Security, 5);

        // Assert
        denied.Should().BeNull();
        result!.Group.Should().Be(Group.None);
        result.Consented.Should().BeFalse();
    }
}
