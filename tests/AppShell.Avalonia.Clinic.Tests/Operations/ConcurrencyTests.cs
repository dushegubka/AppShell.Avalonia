namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class ConcurrencyTests
{
    [Fact]
    public void ConfirmingOldText_DoesNotRemoveAnotherAuthorsDraft()
    {
        // Arrange
        var clinic = new ClinicStore();
        var original = new VisitDraft("Первая", "Запись", "Заключение");
        var newer = new VisitDraft("Вторая", "Запись", "Другое заключение");
        clinic.SaveDraft(Role.Psychiatrist, 3, original);
        var signing = new Request(3, 0, Step.Visit, original.Document);
        clinic.SaveDraft(Role.Psychiatrist, 3, newer);

        // Act
        var result = clinic.Submit(Role.Psychiatrist, signing);

        // Assert
        result.Status.Should().Be(Status.Stale);
        clinic.Draft(Role.Psychiatrist, 3).Should().Be(newer);
        clinic.Version(3).Should().Be(0);
    }

    [Fact]
    public void DuplicateDetection_AlsoCoversUnopenedPatients()
    {
        // Arrange
        var clinic = new ClinicStore();
        var person = Patients.Get(401);

        // Act
        var result = clinic.Register(Role.Registrar, person.Name, person.Birth);

        // Assert
        result.Status.Should().Be(Status.Duplicate);
        clinic.PatientCount.Should().Be(Patients.Count);
    }

    [Fact]
    public void Transfer_RejectsOverlapInNewArea()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Registrar, new Request(402, 0, Step.Book, "Ожидание")
            { Date = DemoCalendar.Today, Time = new TimeOnly(9, 30) }).Success.Should().BeTrue();

        // Act
        var result = clinic.Submit(Role.Head, new Request(402, 1, Step.Transfer, "Основание") { Number = 4 });

        // Assert
        result.Status.Should().Be(Status.Occupied);
        clinic.Identify(Role.Head, 402)!.Area.Should().Be(3);
    }

    [Fact]
    public void Amendment_IsVisibleToItsAuthor()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychologist, new Request(5, 0, Step.Assess, "Первое"));

        // Act
        clinic.Submit(Role.Psychologist, new Request(5, 1, Step.Amend, "Второе") { Number = 1 });

        // Assert
        clinic.History(Role.Psychologist, 5)[0].Corrects.Should().Be(1);
        clinic.History(Role.Nurse, 5).Should().NotContain(e => e.Kind == Step.Amend);
    }

    [Fact]
    public void Chief_HasNoClinicalPermissions()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var permissions = Procedure.All.Where(step => step.Permits(Role.Chief));

        // Assert
        permissions.Should().BeEmpty();
        clinic.Read(Role.Chief, 3).Should().BeNull();
    }
}
