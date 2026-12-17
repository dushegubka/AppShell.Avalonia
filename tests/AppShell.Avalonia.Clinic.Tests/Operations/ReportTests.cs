namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class ReportTests
{
    [Fact]
    public void AggregateTotals_AreConsistentWithBothClinicalEventsAndTheSyntheticArchive()
    {
        // Arrange
        var clinic = new ClinicStore();
        var before = clinic.Statistics(Role.Chief)!;

        // Act
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Visit, "Протокол"));
        var result = clinic.Statistics(Role.Statistician)!;

        // Assert
        result.Encounters.Should().Be(before.Encounters + 1);
        result.Documents.Should().Be(before.Documents + 1);
        result.Activity.Sum(row => row.Visits).Should().Be(result.Encounters);
        result.Activity.Sum(row => row.Documents).Should().Be(result.Documents);
    }

    [Fact]
    public void Workload_FirstAndLastPageDoNotShareHistory()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var history = clinic.History(Role.Head, Patients.Count);
        var earlier = clinic.History(Role.Head, 1);

        // Assert
        history.Should().OnlyContain(entry => entry.PatientId == Patients.Count);
        earlier.Should().OnlyContain(entry => entry.PatientId == 1);
        history.Should().BeInDescendingOrder(entry => entry.At);
    }
}
