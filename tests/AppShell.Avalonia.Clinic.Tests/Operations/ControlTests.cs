namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class ControlTests
{
    [Fact]
    public void Reports_CountDistinctPeopleAndKeepTheSourceDocuments()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Diagnose, "Учебная запись"));
        clinic.Submit(Role.Psychiatrist, new Request(3, 1, Step.Diagnose, "Уточнение"));

        // Act
        var stats = clinic.Statistics(Role.Statistician)!;

        // Assert
        stats.NewDiagnoses.Should().Be(1);
        stats.DiagnosisEntries.Should().Be(2);
        stats.ObservedByGroup.Sum(item => item.Value).Should().Be(stats.Monitoring);
        clinic.Identify(Role.Statistician, 3).Should().BeNull();
    }

    [Fact]
    public void WrongUserCannotPrepareOrChangeAnotherRolesDraft()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var saved = clinic.SaveDraft(Role.Administrator, 3, new VisitDraft("1", "2", "3"));

        // Assert
        saved.Should().BeFalse();
        clinic.Draft(Role.Psychiatrist, 3).Should().Be(VisitDraft.Empty);
    }

    [Fact]
    public void ReferBeforeConsent_DoesNotOpenAccessForPsychologist()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var result = clinic.Submit(Role.Psychiatrist, new Request(4, 0, Step.Refer, "Осмотр"));

        // Assert
        result.Status.Should().Be(Status.Consent);
        clinic.Read(Role.Psychologist, 4).Should().BeNull();
    }

    [Fact]
    public void AfterRefusal_AnUnprocessedRecommendationCannotBeExecuted()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Refer, "Запрос"));
        clinic.Submit(Role.Psychiatrist, new Request(3, 1, Step.Refuse, "Отказ"));

        // Act
        var result = clinic.Submit(Role.Psychologist, new Request(3, 2, Step.Assess, "Заключение"));

        // Assert
        result.Success.Should().BeFalse();
        clinic.Tasks(Role.Psychologist).Should().NotContain(item => item.PatientId == 3);
    }

    [Fact]
    public void LateNotice_SameDayFollowUpIsNotAnInitialVisitAgain()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.SubmitBoard, "Материалы"));
        clinic.Submit(Role.Commission, new Request(3, 1, Step.Establish, "Решение"));
        clinic.Submit(Role.Psychiatrist, new Request(3, 2, Step.Classify, "Группа") { Group = Group.D5 });

        // Act
        clinic.Submit(Role.Psychiatrist, new Request(3, 3, Step.FollowUp, "Приём"));

        // Assert
        clinic.Read(Role.Psychiatrist, 3)!.NextVisit.Should().Be(DemoCalendar.Today.AddMonths(1));
    }
}
