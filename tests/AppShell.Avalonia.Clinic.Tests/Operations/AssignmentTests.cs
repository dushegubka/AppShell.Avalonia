namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;

public sealed class AssignmentTests
{
    [Fact]
    public void SignedVisit_DoesNotLeaveAnUnfulfillableTask()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Refer, "Осмотр"));
        clinic.Submit(Role.Psychologist, new Request(3, 1, Step.Assess, "Заключение"));

        // Act
        clinic.Submit(Role.Psychiatrist, new Request(3, 2, Step.Visit, "Приём")).Success.Should().BeTrue();

        // Assert
        clinic.Tasks(Role.Psychiatrist).Should().NotContain(item => item.PatientId == 3 && item.Action == Step.Visit);
    }

    [Fact]
    public void Corrections_FollowReadAccessToTheirSource()
    {
        // Arrange
        var clinic = new ClinicStore();
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Refer, "Запрос"));
        clinic.Submit(Role.Psychiatrist, new Request(3, 1, Step.Amend, "Уточнение") { Number = 1 });

        // Act
        var history = clinic.History(Role.Psychologist, 3);

        // Assert
        history[0].Corrects.Should().Be(1);
        clinic.History(Role.Nurse, 3).Should().NotContain(entry => entry.Corrects == 1);
    }

    [Fact]
    public void Leave_RequiresASubstituteFromTheSameUnitAndRole()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        var result = clinic.Team.ToggleLeave(Role.Head, 1);
        var team = clinic.Team.List(Role.Head);
        var first = team.First(member => member.Id == 1);

        // Assert
        result.Should().Be(Status.Done);
        team.Should().Contain(member => member.Id == first.Substitute && member.Role == first.Role &&
                                        member.Unit == first.Unit && !member.Away);
    }
}
