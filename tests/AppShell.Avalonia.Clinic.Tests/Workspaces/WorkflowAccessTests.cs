namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Clinic.Views;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;

public sealed class WorkflowAccessTests
{
    [AvaloniaTheory]
    [InlineData(Role.Registrar, Module.People)]
    [InlineData(Role.Psychologist, Module.Inbox)]
    [InlineData(Role.Head, Module.Team)]
    [InlineData(Role.Security, Module.Audit)]
    [InlineData(Role.Statistician, Module.Metrics)]
    [InlineData(Role.Administrator, Module.Sync)]
    [InlineData(Role.Commission, Module.Boards)]
    public async Task Workspace_EmployeesSeeOnlyTheirTools(Role role, Module module)
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            var token = TestContext.Current.CancellationToken;

            // Act
            await model.ChangeRoleAsync(role, token).WaitAsync(TimeSpan.FromSeconds(4), token);
            await model.OpenAsync(module, token).WaitAsync(TimeSpan.FromSeconds(4), token);

            // Assert
            model.HasWork.Should().BeTrue();
            model.Role.Should().Be(role);
            model.Menu.Should().Contain(item => item.Module == module);
            if (role != Role.Security)
            {
                model.Menu.Should().NotContain(item => item.Module == Module.Audit);
            }

            if (role is Role.Security or Role.Registrar or Role.Administrator or Role.Statistician)
            {
                model.History.Items.Should().BeEmpty();
            }
        }
        finally
        {
            window.Close();
        }
    }
}
