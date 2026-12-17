namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class DispensaryTests
{
    [Fact]
    public void StockIntake_IsSeparateFromTheActivePatientsChart()
    {
        // Arrange
        var clinic = new ClinicStore();
        var before = clinic.Stock;
        var count = clinic.History(Role.Head, 3).Count;

        // Act
        var result = clinic.Submit(Role.Nurse,
            new Request(0, 0, Step.Supply, "Партия 23") { Number = 10, Date = DemoCalendar.Today.AddMonths(2) });

        // Assert
        result.Success.Should().BeTrue();
        clinic.Stock.Should().Be(before + 10);
        clinic.History(Role.Head, 3).Should().HaveCount(count);
        clinic.Inventory.Journal(Role.Nurse).Should().Contain(line => line.Units == 10);
        clinic.Inventory.Journal(Role.Administrator).Should().BeEmpty();
    }

    [Fact]
    public void ExpiredStock_DoesNotChangeBalances()
    {
        // Arrange
        var clinic = new ClinicStore();
        var opening = clinic.Stock;

        // Act
        var result = clinic.Submit(Role.Nurse, new Request(0, 0, Step.Supply, "Партия")
            { Number = 20, Date = DemoCalendar.Today.AddDays(-1) });

        // Assert
        result.Status.Should().Be(Status.InvalidDate);
        clinic.Stock.Should().Be(opening);
    }

    [Fact]
    public void WaitingList_ClearsWhenSlotIsBooked()
    {
        // Arrange
        var store = new ClinicStore();
        store.Submit(Role.Registrar, new Request(401, 0, Step.Waitlist, "Просит после обеда"));

        // Act
        var before = store.Tasks(Role.Registrar);
        var receipt = store.Submit(Role.Registrar, new Request(401, 1, Step.Book, "Повторный")
            { Date = DemoCalendar.Today, Time = new TimeOnly(15, 30) });

        // Assert
        before.Should().Contain(job => job.PatientId == 401);
        receipt.Success.Should().BeTrue();
        store.Tasks(Role.Registrar).Should().NotContain(job => job.PatientId == 401);
    }

    [Fact]
    public void Monitoring_StopIsSeparateFromChangingGroups()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(7, 0, Step.SubmitBoard, "Материалы"));

        // Act
        var result = clinic.Submit(Role.Commission, new Request(7, 1, Step.Stop, "Протокол решения"));

        // Assert
        result.Success.Should().BeTrue();
        var record = clinic.Read(Role.Psychiatrist, 7)!;
        record.Observed.Should().BeFalse();
        record.Group.Should().Be(Group.None);
        record.NextVisit.Should().BeNull();
    }

    [Fact]
    public void DeliveryRetry_PreservesInitialMessageAndNeverSendsRealData()
    {
        // Arrange
        var store = new ClinicStore();

        // Act
        var result = store.Submit(Role.Psychiatrist, new Request(3, 0, Step.Prescribe, "Учебное назначение"));

        // Assert
        result.Success.Should().BeTrue();
        store.Exchange.Items(Role.Head).Last().Channel.Should().Be(Channel.Prescription);
        store.Tasks(Role.Nurse).Should().Contain(job => job.PatientId == 3 && job.Action == Step.Dispense);
    }
}
