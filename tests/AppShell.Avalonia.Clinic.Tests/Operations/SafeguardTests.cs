namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class SafeguardTests
{
    [Fact]
    public void ChildUnderFifteen_RequiresVerifiedRepresentative()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var adult = clinic.Submit(Role.Psychiatrist, new Request(10, 0, Step.Consent, "Согласен"));
        var child = clinic.Submit(Role.Child, new Request(10, 0, Step.Consent, "Согласен"));
        var unverified = clinic.Submit(Role.Child, new Request(10, 0, Step.Representative, "Родитель"));
        var valid = clinic.Submit(Role.Child, new Request(10, 0, Step.Representative, "Проверено") { Verified = true });

        // Assert
        adult.Status.Should().Be(Status.Forbidden);
        child.Status.Should().Be(Status.Representative);
        unverified.Status.Should().Be(Status.Representative);
        valid.Status.Should().Be(Status.Done);
        clinic.Version(10).Should().Be(1);
    }

    [Fact]
    public void DispensaryObservation_DoesNotConferConsentToTreatment()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(7, 0, Step.Refuse, "Отказ"));

        // Act
        var prescription = clinic.Submit(Role.Psychiatrist, new Request(7, 1, Step.Prescribe, "Учебная запись"));

        // Assert
        clinic.Read(Role.Psychiatrist, 7)!.Observed.Should().BeTrue();
        prescription.Status.Should().Be(Status.Consent);
    }

    [Fact]
    public void BookingCollisions_DoNotReplaceOtherAppointments()
    {
        // Arrange
        var clinic = new ClinicStore();
        var request = new Request(401, 0, Step.Book, "Повторный")
        {
            Date = DemoCalendar.Today, Time = new TimeOnly(9, 30)
        };

        // Act
        var result = clinic.Submit(Role.Registrar, request);

        // Assert
        result.Status.Should().Be(Status.Occupied);
        clinic.Version(401).Should().Be(0);
    }

    [Fact]
    public void BedAssignment_PreventsDoubleAdmission()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Referral, "Направление"));

        // Act
        var result = clinic.Submit(Role.Psychiatrist, new Request(3, 1, Step.Admit, "Приём") { Number = 4 });

        // Assert
        result.Status.Should().Be(Status.Occupied);
        clinic.Read(Role.Psychiatrist, 3)!.Ward.Should().Be(Admission.Referred);
    }

    [Fact]
    public void Revision_CannotReferToAnotherChartOrOverwriteTheOriginal()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Visit, "Исходный текст"));

        // Act
        var invalid = clinic.Submit(Role.Psychiatrist, new Request(4, 0, Step.Amend, "Чужая запись") { Number = 1 });
        var corrected = clinic.Submit(Role.Psychiatrist, new Request(3, 1, Step.Amend, "Дополнение") { Number = 1 });

        // Assert
        invalid.Status.Should().Be(Status.Sequence);
        corrected.Success.Should().BeTrue();
        var history = clinic.History(Role.Psychiatrist, 3);
        history[0].Corrects.Should().Be(1);
        history[1].Text.Should().Be("Исходный текст");
    }

    [Fact]
    public void Registration_FindsExistingPersonAndSupportsNewSyntheticRecords()
    {
        // Arrange
        var clinic = new ClinicStore();
        var existing = Patients.Get(3);

        // Act
        var duplicate = clinic.Register(Role.Registrar, existing.Name, existing.Birth);
        var created = clinic.Register(Role.Registrar, "Учебная Карта", new DateOnly(2002, 1, 15));

        // Assert
        duplicate.Status.Should().Be(Status.Duplicate);
        created.PatientId.Should().Be(Patients.Count + 1);
        clinic.Read(Role.Psychiatrist, created.PatientId)!.Person.Name.Should().Be("Учебная Карта");
        clinic.History(Role.Psychiatrist, created.PatientId).Should().BeEmpty();
    }
}
