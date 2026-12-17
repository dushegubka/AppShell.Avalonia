namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class ChartTests
{
    [Fact]
    public void NewRecord_DoesNotInheritAnUnrelatedAppointmentsConsent()
    {
        // Arrange
        var clinic = new ClinicStore();
        var booking = new Request(1, 0, Step.Book, "Новый визит")
            { Date = DemoCalendar.Today.AddDays(1), Time = new TimeOnly(11, 0) };

        // Act
        var scheduled = clinic.Submit(Role.Registrar, booking);

        // Assert
        scheduled.Success.Should().BeTrue();
        clinic.Read(Role.Psychiatrist, 1)!.Consented.Should().BeFalse();
    }

    [Fact]
    public void ClinicalCasesAreNeverAutoClassified()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var recorded = clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Diagnose, "Демо"));

        // Assert
        recorded.Success.Should().BeTrue();
        var state = clinic.Read(Role.Psychiatrist, 3)!;
        state.Group.Should().Be(Group.None);
        state.ReviewDue.Should().BeNull();
        state.Observed.Should().BeFalse();
    }
}
