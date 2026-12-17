namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.Views;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class SectionRoutingTests
{
    [AvaloniaFact]
    public async Task Switch_DeskAndDirectory_UsesRealSectionsAndPreservesDraft()
    {
        // Arrange
        var workspace = Workspace.Create();
        var model = workspace.Model;
        var token = TestContext.Current.CancellationToken;
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var shell = window.GetVisualDescendants().OfType<AppShell>().Single();
            var desk = shell.SelectedSection;
            model.Editor.Notes = "Сохранить";

            // Act
            await model.OpenAsync(Module.People, token);
            shell.SelectedSection.Should().NotBeSameAs(desk);
            shell.SelectedSection!.Id.Should().Be(nameof(Module.People));
            await model.Navigation.BackAsync(token);

            // Assert
            shell.SelectedSection.Should().BeSameAs(desk);
            model.Editor.Notes.Should().Be("Сохранить");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ChangeRole_RemovesPreviouslyAccessibleDestinations()
    {
        // Arrange
        var workspace = Workspace.Create();
        var model = workspace.Model;
        var token = TestContext.Current.CancellationToken;
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var shell = window.GetVisualDescendants().OfType<AppShell>().Single();
            await model.OpenAsync(Module.People, token);

            // Act
            await model.ChangeRoleAsync(Role.Security, token);
            await model.OpenAsync(Module.People, token);
            await model.Navigation.BackAsync(token);

            // Assert
            shell.SelectedSection!.Id.Should().Be(nameof(Module.Audit));
            shell.NavigationItems.Should().NotContain(item => item.Section.Id == nameof(Module.People));
            shell.NavigationItems.Should().NotContain(item => item.Section.Id == nameof(Module.Desk));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ReusedActions_ChangingPatient_RefreshesContextAndTitle()
    {
        // Arrange
        var workspace = Workspace.Create();
        var model = workspace.Model;
        var token = TestContext.Current.CancellationToken;
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            await model.ChangeRoleAsync(Role.Registrar, token);
            await model.SelectAsync(3, token);
            Dispatcher.UIThread.RunJobs();
            var view = window.GetVisualDescendants().OfType<global::AppShell.Avalonia.Clinic.Views.Work.WorkView>()
                .Single();
            var first = model.Person!.Name;

            // Act
            await model.SelectAsync(4, token);
            Dispatcher.UIThread.RunJobs();

            // Assert
            var captions = view.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBlock>()
                .Select(block => block.Text).ToList();
            captions.Should().Contain(model.Person!.Name);
            captions.Should().NotContain(first);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task RejectedDesk_LeavesCurrentPatientAndRegionUntouched()
    {
        // Arrange
        var workspace = Workspace.Create();
        var model = workspace.Model;
        var token = TestContext.Current.CancellationToken;
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var shell = window.GetVisualDescendants().OfType<AppShell>().Single();
            var desk = shell.SelectedSection!;
            await model.OpenAsync(Module.People, token);
            global::Avalonia.Controls.TabbedPage.SetIsTabEnabled(desk, false);

            // Act
            await model.SelectAsync(4, token);

            // Assert
            model.PatientId.Should().Be(3);
            shell.SelectedSection!.Id.Should().Be(nameof(Module.People));
            model.Navigation.Chart.Current.CurrentContent.Should().BeNull();
        }
        finally
        {
            window.Close();
        }
    }
}
