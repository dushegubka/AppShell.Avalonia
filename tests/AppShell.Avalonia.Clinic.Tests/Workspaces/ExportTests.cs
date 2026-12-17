namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;
using global::AppShell.Avalonia.Clinic.Presentation;
using System.Text;

public sealed class ExportTests
{
    [Fact]
    public void Build_SyntheticEntry_ProducesPortableDocument()
    {
        // Arrange
        var clinic = new ClinicStore();
        var patient = Patients.Get(3);
        var entry = clinic.History(Role.Psychiatrist, patient.Id)[0];

        // Act
        var data = DemoPdf.Render(patient, entry, TestContext.Current.CancellationToken);

        // Assert
        Encoding.ASCII.GetString(data.AsSpan(0, 5)).Should().Be("%PDF-");
        Encoding.ASCII.GetString(data.AsSpan(data.Length - 40)).Should().Contain("%%EOF");
    }
}
