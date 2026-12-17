namespace AppShell.Avalonia.Clinic.Tests.Operations;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;

public sealed class OutboxTests
{
    [Fact]
    public void FullQueue_ReportsTheLossWithoutChangingTheClinicalRecord()
    {
        // Arrange
        var clinic = new ClinicStore();

        // Act
        for (var index = 0; index < 121; index++)
        {
            var revision = clinic.Version(3);
            clinic.Submit(Role.Psychiatrist, new Request(3, revision, Step.Diagnose, "Проверка очереди"))
                .Success.Should().BeTrue();
        }

        // Assert
        clinic.Exchange.Items(Role.Head).Should().HaveCount(128);
        clinic.Exchange.Dropped.Should().Be(1);
        clinic.Version(3).Should().Be(121);
    }
}
