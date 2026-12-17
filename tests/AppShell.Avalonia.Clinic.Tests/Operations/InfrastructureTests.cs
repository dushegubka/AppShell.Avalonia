namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class InfrastructureTests
{
    [Fact]
    public void DemoExport_FailureRetainsTicketAndSupportsRetry()
    {
        // Arrange
        var clinic = new ClinicStore();
        var ticket = clinic.Exchange.Items(Role.Head)[0];

        // Act
        clinic.Exchange.Advance(Role.Registrar, ticket.Id).Should().Be(Status.Forbidden);
        clinic.Exchange.Advance(Role.Head, ticket.Id).Should().Be(Status.Done);
        var stage = clinic.Exchange.Items(Role.Head).Single(item => item.Id == ticket.Id).Stage;
        clinic.Exchange.Advance(Role.Head, ticket.Id);
        clinic.Exchange.Advance(Role.Head, ticket.Id);

        // Assert
        stage.Should().Be(Delivery.Failed);
        clinic.Exchange.Items(Role.Head).Single(item => item.Id == ticket.Id).Stage.Should().Be(Delivery.Accepted);
        clinic.Exchange.Items(Role.Registrar).Should().BeEmpty();
    }

    [Fact]
    public void ReceiptDate_OnlyAQualifiedEventStartsThreeDayDeadline()
    {
        // Arrange
        var store = new ClinicStore();
        var before = store.Read(Role.Psychiatrist, 3)!;

        // Act
        var receipt = store.Submit(Role.Psychiatrist,
            new Request(3, 0, Step.Epicrisis, "Учебная выписка") { Verified = true });
        var after = store.Read(Role.Psychiatrist, 3)!;

        // Assert
        before.ReviewDue.Should().BeNull();
        receipt.Success.Should().BeTrue();
        after.ReviewDue.Should().Be(new DateOnly(2026, 12, 22));
        after.Observed.Should().BeFalse();
    }

    [Fact]
    public void Schedule_IsolatedByAssignmentAndRole()
    {
        // Arrange
        var store = new ClinicStore();

        // Act
        var calendar = store.Schedule(Role.Child, DemoCalendar.Today);
        var jobs = store.Tasks(Role.Psychologist);

        // Assert
        calendar.Should().HaveCount(3).And.OnlyContain(item => item.Person.Child);
        jobs.Should().ContainSingle().Which.PatientId.Should().Be(5);
        store.Identify(Role.Psychologist, 3).Should().BeNull();
        store.Identify(Role.Administrator, 5).Should().BeNull();
    }

    [Fact]
    public async Task Directory_SearchByCardAndNameIsBoundedAndAppliesAccess()
    {
        // Arrange
        var store = new ClinicStore();

        // Act
        var directory = store.Directory(Role.Registrar);
        var byCard = await directory.SearchAsync("МК-100000", TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);
        var byName = await directory.SearchAsync("соколова мария", TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);
        var denied = await store.Directory(Role.Administrator).SearchAsync("3", TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

        // Assert
        byCard.Single().Id.Should().Be(100000);
        byName.Should().Contain(patient => patient.Id == 3);
        byName.Count.Should().BeLessThanOrEqualTo(80);
        denied.Should().BeEmpty();
    }

    [Fact]
    public void ResourceManagement_HasRestrictedEditAndCounts()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var forbidden = clinic.Team.ToggleLeave(Role.Psychiatrist, 1);
        var approved = clinic.Team.ToggleLeave(Role.Head, 1);

        // Assert
        forbidden.Should().Be(Status.Forbidden);
        approved.Should().Be(Status.Done);
        clinic.Team.List(Role.Head).Should().HaveCount(250);
        clinic.Team.List(Role.Head).First(item => item.Id == 1).Away.Should().BeTrue();
        clinic.Team.List(Role.Nurse).Should().BeEmpty();
        clinic.Statistics(Role.Chief)!.Documents.Should().Be(5_000_000);
        clinic.Statistics(Role.Nurse).Should().BeNull();
    }
}
