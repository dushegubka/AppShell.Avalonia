namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.Views;
using global::AppShell.Avalonia.Clinic.Views.Visit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class CompactTests
{
    [AvaloniaFact]
    public async Task Back_LeavesEditorButRetainsDraftOnSamePatient()
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace) { Width = 390, Height = 820 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            var editor = window.GetVisualDescendants().OfType<VisitPad>().Single();
            OpenEditor(window);
            editor.IsEffectivelyVisible.Should().BeTrue();
            model.Editor.Notes = "Сохранить";

            // Act
            await model.BackCommand.ExecuteAsync(null)
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);

            // Assert
            editor.IsEffectivelyVisible.Should().BeFalse();
            window.GetVisualDescendants().OfType<PatientPage>().Single().IsEffectivelyVisible.Should().BeTrue();
            model.PatientId.Should().Be(3);
            model.Editor.Notes.Should().Be("Сохранить");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task KeyboardResize_LeavesFocusedFieldInTheScrollablePartOfTheEditor()
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace) { Width = 390, Height = 820 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            OpenEditor(window);
            Dispatcher.UIThread.RunJobs();
            var editor = window.GetVisualDescendants().OfType<VisitPad>().Single();
            var field = editor.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "Conclusion");
            field.Focus();
            var scroll = field.GetVisualAncestors().OfType<ScrollViewer>().First();

            // Act
            window.Height = 540;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Dispatcher.UIThread.RunJobs();

            // Assert
            var point = field.TranslatePoint(default, scroll);
            point.HasValue.Should().BeTrue();
            point.GetValueOrDefault().Y.Should().BeGreaterThanOrEqualTo(-1);
            (point.GetValueOrDefault().Y + field.Bounds.Height).Should()
                .BeLessThanOrEqualTo(scroll.Viewport.Height + 1);
        }
        finally
        {
            window.Close();
        }
    }

    private static void OpenEditor(Window window)
    {
        var button = window.GetVisualDescendants().OfType<Button>().Single(item => item.Name == "OpenEditor");
        button.Command!.Execute(button.CommandParameter);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task Schedule_ReopenCurrentRecord_ReturnsToCardWithoutLosingData()
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace) { Width = 390, Height = 820 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var model = workspace.Model;
            model.Editor.Notes = "Сохранить";
            var selectQueue = window.GetVisualDescendants().OfType<Button>().Single(item => item.Name == "OpenQueue");
            selectQueue.Command!.Execute(null);
            var card = window.GetVisualDescendants().OfType<PatientPage>().Single();
            card.IsEffectivelyVisible.Should().BeFalse();

            // Act
            await model.SelectAsync(model.PatientId, TestContext.Current.CancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();

            // Assert
            card.IsEffectivelyVisible.Should().BeTrue();
            model.Editor.Notes.Should().Be("Сохранить");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task DocumentChanges_AreVisibleOnlyOnTheCorrectWorkplace()
    {
        // Arrange
        var clinic = new ClinicStore();
        await using var a = new Workspace(clinic, Role.Psychiatrist, null);
        await using var b = new Workspace(clinic, Role.Psychologist, null);
        a.Model.Editor.Notes = "Запись врача";
        clinic.Submit(Role.Psychiatrist, new Request(3, 0, Step.Refer, "Осмотр"));

        // Act
        clinic.Submit(Role.Psychologist, new Request(3, 1, Step.Assess, "Заключение"));

        // Assert
        a.Model.Editor.Notes.Should().Be("Запись врача");
        b.Model.Editor.Notes.Should().BeEmpty();
        clinic.History(Role.Registrar, 3).Should().BeEmpty();
    }
}
