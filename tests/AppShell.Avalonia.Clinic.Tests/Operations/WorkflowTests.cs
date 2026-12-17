namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class WorkflowTests
{
    private static Receipt Send(ClinicStore store, Role role, int id, Step step, Group group = Group.None) =>
        store.Submit(role, new Request(id, store.Version(id), step, "Учебная запись") { Group = group });

    [Fact]
    public void Visit_ToReport_ToCommission_NoAutomaticObservation()
    {
        // Arrange
        var clinic = new ClinicStore();
        const int Patient = 3;

        // Act
        Send(clinic, Role.Psychiatrist, Patient, Step.Refer).Status.Should().Be(Status.Done);
        var report = Send(clinic, Role.Psychologist, Patient, Step.Assess);
        var sent = Send(clinic, Role.Psychiatrist, Patient, Step.SubmitBoard);

        // Assert
        report.Status.Should().Be(Status.Done);
        sent.Status.Should().Be(Status.Done);
        clinic.Read(Role.Psychiatrist, Patient)!.Observed.Should().BeFalse();
        clinic.Tasks(Role.Commission).Should().Contain(job => job.PatientId == Patient);

        // Act
        Send(clinic, Role.Commission, Patient, Step.Establish).Status.Should().Be(Status.Done);
        Send(clinic, Role.Psychiatrist, Patient, Step.Classify, Group.D3).Status.Should().Be(Status.Done);
        var state = clinic.Read(Role.Psychiatrist, Patient)!;

        // Assert
        state.Observed.Should().BeTrue();
        state.Group.Should().Be(Group.D3);
        state.NoticeDue.Should().Be(new DateOnly(2027, 1, 11));
        state.NextVisit.Should().Be(new DateOnly(2027, 3, 17));
    }

    [Fact]
    public void ReturnForRevision_KeepsHistoryAndRequiresAnotherSubmission()
    {
        // Arrange
        var clinic = new ClinicStore();
        Send(clinic, Role.Psychiatrist, 3, Step.SubmitBoard);

        // Act
        Send(clinic, Role.Commission, 3, Step.Revise).Status.Should().Be(Status.Done);
        var rejected = Send(clinic, Role.Commission, 3, Step.Establish);

        // Assert
        rejected.Status.Should().Be(Status.Forbidden);
        clinic.Read(Role.Commission, 3).Should().BeNull();
        clinic.Read(Role.Psychiatrist, 3)!.Observed.Should().BeFalse();
        clinic.History(Role.Psychiatrist, 3).Should().Contain(item => item.Kind == Step.Revise);
    }

    [Fact]
    public void MissingRationale_OrWrongRole_CannotOpenObservation()
    {
        // Arrange
        var clinic = new ClinicStore();
        Send(clinic, Role.Psychiatrist, 3, Step.SubmitBoard);
        var version = clinic.Version(3);

        // Act
        var denied = Send(clinic, Role.Psychiatrist, 3, Step.Establish);
        var missing = clinic.Submit(Role.Commission, new Request(3, version, Step.Establish, "  "));

        // Assert
        denied.Status.Should().Be(Status.Forbidden);
        missing.Status.Should().Be(Status.Required);
        clinic.Version(3).Should().Be(version);
        clinic.Read(Role.Commission, 3)!.Observed.Should().BeFalse();
    }

    [Fact]
    public void SameRevisionInTwoWindows_CannotOverwriteASignedRecord()
    {
        // Arrange
        var clinic = new ClinicStore();
        var request = new Request(3, clinic.Version(3), Step.Visit, "Осмотр завершён");

        // Act
        var signed = clinic.Submit(Role.Psychiatrist, request);
        var stale = clinic.Submit(Role.Psychiatrist, request);

        // Assert
        signed.Status.Should().Be(Status.Done);
        stale.Status.Should().Be(Status.Stale);
        clinic.History(Role.Psychiatrist, 3).Count(x => x.Text == request.Note).Should().Be(1);
    }

    [Fact]
    public void Appointment_WithoutConsent_RequiresSeparateDecisionBeforeTreatment()
    {
        // Arrange
        var clinic = new ClinicStore();
        const int Patient = 401;
        var booked = clinic.Submit(Role.Registrar, new Request(Patient, 0, Step.Book, "Запись")
        {
            Date = DemoCalendar.Today,
            Time = new TimeOnly(17, 15)
        });

        // Act
        Send(clinic, Role.Registrar, Patient, Step.Arrive).Status.Should().Be(Status.Done);
        var result = Send(clinic, Role.Psychiatrist, Patient, Step.Visit);

        // Assert
        booked.Status.Should().Be(Status.Done);
        result.Status.Should().Be(Status.Consent);
        clinic.Read(Role.Psychiatrist, Patient)!.Observed.Should().BeFalse();
    }

    [Fact]
    public void Access_IsCheckedAtServiceBoundaryAndDenialsAreAudited()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var result = Send(clinic, Role.Administrator, 3, Step.Assess);
        var chart = clinic.Read(Role.Registrar, 3);

        // Assert
        result.Status.Should().Be(Status.Forbidden);
        chart.Should().BeNull();
        clinic.History(Role.Administrator, 3).Should().BeEmpty();
        clinic.History(Role.Registrar, 3).Should().BeEmpty();
        clinic.Audit(Role.Security).Should().Contain(entry => entry.Denied);
        clinic.Audit(Role.Nurse).Should().BeEmpty();
    }

    [Fact]
    public void PrescribingAndDispensing_RequirePriorOrderAndStock()
    {
        // Arrange
        var clinic = new ClinicStore();
        var stock = clinic.Stock;

        // Act
        Send(clinic, Role.Nurse, 3, Step.Dispense).Status.Should().Be(Status.Sequence);
        Send(clinic, Role.Psychiatrist, 3, Step.Prescribe).Status.Should().Be(Status.Done);
        Send(clinic, Role.Nurse, 3, Step.Dispense).Status.Should().Be(Status.Done);
        var repeat = Send(clinic, Role.Nurse, 3, Step.Dispense);

        // Assert
        repeat.Status.Should().Be(Status.Sequence);
        clinic.Stock.Should().Be(stock - 1);
    }
}
