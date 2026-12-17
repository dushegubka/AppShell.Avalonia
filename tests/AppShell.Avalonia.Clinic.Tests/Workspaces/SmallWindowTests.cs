namespace AppShell.Avalonia.Clinic.Tests.Workspaces;

using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Composition;
using global::AppShell.Avalonia.Clinic.Controls;
using global::AppShell.Avalonia.Clinic.Views;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class SmallWindowTests
{
    [AvaloniaTheory]
    [InlineData(360, 580)]
    [InlineData(390, 650)]
    public void ShortDisplay_HasRoomToReadHistoryAndIdentity(int width, int height)
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace) { Width = width, Height = height };

        // Act
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var view = window.GetVisualDescendants().OfType<Timeline>().Single();
            var header = window.GetVisualDescendants().OfType<PatientHeader>().Single();
            var list = view.GetVisualDescendants().OfType<ListBox>().Single();

            // Assert
            header.IsEffectivelyVisible.Should().BeTrue();
            header.Bounds.Height.Should().BeLessThan(115);
            list.Bounds.Height.Should().BeGreaterThan(108);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Phone_HasTouchAccessToHideAndRestoreChart()
    {
        // Arrange
        var workspace = Workspace.Create();
        var window = new MainWindow(workspace) { Width = 360, Height = 580 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var view = window.GetVisualDescendants().OfType<PatientHeader>().Single();
            var buttons = window.GetVisualDescendants().OfType<Button>().ToList();
            var hide = buttons.Single(button => button.Command == workspace.Model.LockCommand);
            var resume = buttons.Single(button => button.Command == workspace.Model.UnlockCommand);

            // Act
            hide.IsEffectivelyVisible.Should().BeTrue();
            hide.Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();

            // Assert
            view.IsEffectivelyVisible.Should().BeFalse();
            resume.IsEffectivelyVisible.Should().BeTrue();
            resume.Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();
            view.IsEffectivelyVisible.Should().BeTrue();
            resume.IsEffectivelyVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }
}
