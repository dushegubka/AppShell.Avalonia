namespace AppShell.Avalonia.Clinic.Tests.Simulation;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class DemoTests
{
    [Fact]
    public void Calendar_UsesTransferredDaysOffAndWorkingSaturday()
    {
        // Arrange
        var december = new DateOnly(2026, 12, 29);

        // Act
        var deadline = DemoCalendar.AddWorkdays(december, 3);
        var saturday = DemoCalendar.AddWorkdays(new DateOnly(2027, 2, 19), 1);

        // Assert
        deadline.Should().Be(new DateOnly(2027, 1, 12));
        saturday.Should().Be(new DateOnly(2027, 2, 20));
    }

    [Fact]
    public void History_MaterializesOnlyOneSyntheticChartAtATime()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var entries = clinic.History(Role.Psychiatrist, 100000);

        // Assert
        entries.Should().HaveCount(50);
        entries.Count(x => x.Kind == Step.Visit).Should().Be(20);
        entries.Should().OnlyContain(x => x.PatientId == 100000);
        clinic.History(Role.Psychiatrist, 100001).Should().BeEmpty();
        clinic.PatientCount.Should().Be(100000);
    }

    [Fact]
    public void Drafts_AreIsolatedByRoleAndPatientAndResetWithNewDay()
    {
        // Arrange
        var clinic = new ClinicStore();
        var input = new VisitDraft("Первая часть", "Осмотр", "Вывод");

        // Act
        clinic.SaveDraft(Role.Psychiatrist, 3, input);

        // Assert
        clinic.Draft(Role.Psychiatrist, 3).Should().Be(input);
        clinic.Draft(Role.Psychiatrist, 4).Should().NotBe(input);
        clinic.Draft(Role.Nurse, 3).Should().NotBe(input);
        new ClinicStore().Draft(Role.Psychiatrist, 3).Should().NotBe(input);
    }
}
