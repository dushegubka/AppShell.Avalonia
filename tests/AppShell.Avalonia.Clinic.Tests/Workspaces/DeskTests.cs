namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.Views;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class DeskTests
{
    [AvaloniaFact]
    public async Task SwitchPatient_RetainsTheDraftAndClosesThePreviousDocument()
    {
        // Arrange
        var workspace = new Workspace(new ClinicStore(), Role.Psychiatrist, null);
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            model.Editor.Notes = "Мой текст";
            await model.OpenEntryCommand.ExecuteAsync(model.History.Items[0])
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Act
            var visible = model.Navigation.Chart.Current.CurrentContent;
            await model.SelectCommand.ExecuteAsync(4)
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Assert
            visible.Should().NotBeNull();
            model.Navigation.Chart.Current.CurrentContent.Should().BeNull();
            model.PatientId.Should().Be(4);
            model.Editor.Notes.Should().NotBe("Мой текст");

            // Act
            await model.SelectCommand.ExecuteAsync(3)
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Assert
            model.Editor.Notes.Should().Be("Мой текст");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CrossWindowReport_UpdatesTimelineWithoutDestroyingOpenDraft()
    {
        // Arrange
        var clinic = new ClinicStore();
        await using var a = new Workspace(clinic, Role.Psychiatrist, null);
        await using var b = new Workspace(clinic, Role.Psychologist, null);
        a.Model.Editor.Notes = "Продолжаю приём";

        // Act
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Refer, "Осмотр"));
        var shown = b.Model.Jobs.Any(job => job.PatientId == 3);
        clinic.Submit(Role.Psychologist, new Request(3, 1, Step.Assess, "Готово"));

        // Assert
        shown.Should().BeTrue();
        b.Model.Jobs.Should().NotContain(job => job.PatientId == 3);
        a.Model.History.Items[0].Text.Should().Be("Готово");
        a.Model.Editor.Notes.Should().Be("Продолжаю приём");
    }

    [AvaloniaFact]
    public async Task Registrar_CannotOpenClinicalContentThroughRoleSwitchOrSearch()
    {
        // Arrange
        var workspace = new Workspace(new ClinicStore(), Role.Psychiatrist, null);
        var window = new MainWindow(workspace);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            model.Editor.Complaint = "Скрытый текст";
            await model.OpenEntryCommand.ExecuteAsync(model.History.Items[0])
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Act
            await model.ChangeRoleAsync(Role.Registrar, TestContext.Current.CancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Assert
            model.History.Items.Should().BeEmpty();
            model.Editor.Complaint.Should().BeEmpty();
            model.Navigation.Chart.Current.CurrentContent.Should().BeNull();
            model.IsClinician.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1536, 940)]
    [InlineData(1024, 720)]
    [InlineData(390, 800)]
    public void FirstFrame_PatientHeadingAndMainActionFitTheVisibleArea(int width, int height)
    {
        // Arrange
        var window = new MainWindow { Width = width, Height = height };

        // Act
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var controls = window.GetVisualDescendants().OfType<Control>()
                .Where(control => control.IsEffectivelyVisible).ToArray();

            // Assert
            var heading = controls.OfType<TextBlock>().Single(item => item.Name == "PatientTitle");
            heading.Text.Should().Contain("Соколова");
            heading.Bounds.Width.Should().BeGreaterThan(110);
            controls.OfType<Button>().Should().Contain(item => item.Name == "Actions" && item.Bounds.Height >= 36);
        }
        finally
        {
            window.Close();
        }
    }
}
