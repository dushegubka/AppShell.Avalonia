namespace AppShell.Avalonia.Dispatch.Tests.Desk;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Dispatch.Views.Forms;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Dispatch.Composition;
using global::AppShell.Avalonia.Dispatch.Controls.Desk;
using global::AppShell.Avalonia.Dispatch.Controls.Diagram;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Dispatch.Views;

public sealed class DisplayTests
{
    [AvaloniaFact]
    public async Task Revision_InConstrainedSheet_KeepsTextAndSubmitInsideViewport()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(6);
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Width = 405;
        window.Show();
        try
        {
            var host = window.GetVisualDescendants()
                .OfType<global::AppShell.Avalonia.Overlays.Hosting.AppShellOverlayHost>().Single();
            host.MaxBottomSheetHeight = 310;

            // Act
            var open = desk.EditCommand.ExecuteAsync(desk.Schedule.Selected);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var view = host.BottomSheet!.Content.Should().BeOfType<RevisionView>().Which;
            var submit = view.GetVisualDescendants().OfType<Button>()
                .Single(button => button.Classes.Contains("primary"));
            var point = submit.TranslatePoint(new Point(0, submit.Bounds.Height), view);

            // Assert
            point!.Value.Y.Should().BeInRange(submit.Bounds.Height, 310);
            await desk.Session.Navigation.GoBackAsync().WaitAsync(timeout);
            await open.WaitAsync(timeout);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1200)]
    [InlineData(400)]
    public async Task Filter_WhenCommandIsInFlight_UsesAnchoredPopupOnlyAtWideWidths(int width)
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(6);
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Width = width;
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var host = window.GetVisualDescendants()
                .OfType<global::AppShell.Avalonia.Overlays.Hosting.AppShellOverlayHost>().Single();
            var anchor = window.GetVisualDescendants().OfType<Button>()
                .Single(button => button.Command == desk.FilterCommand);

            // Act
            var open = desk.FilterCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();

            // Assert
            open.IsCompleted.Should().BeFalse();
            if (width > 800)
            {
                anchor.IsEffectivelyEnabled.Should().BeTrue();
                host.BottomSheet.Should().BeNull();
                host.Dialog.Should().BeNull();
            }
            else
            {
                host.BottomSheet.Should().NotBeNull();
            }

            await desk.Session.Navigation.GoBackAsync().WaitAsync(timeout);
            await open.WaitAsync(timeout);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Revision_WhenViewportShrinks_LeavesFocusedReasonAboveKeyboard()
    {
        // Arrange
        var form = new RevisionView();
        var window = new Window { Width = 380, Height = 620, Content = form };
        try
        {
            window.Show();
            window.UpdateLayout();
            var reason = form.GetVisualDescendants().OfType<TextBox>().Single();
            reason.Focus().Should().BeTrue();
            Dispatcher.UIThread.RunJobs();

            // Act
            window.Height = 270;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // Assert
            // A dispatcher must be able to review the old time without hiding the entry or submit action.
            var viewport = form.GetVisualDescendants().OfType<ScrollViewer>().First();
            viewport.ScrollToHome();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var point = reason.TranslatePoint(new Point(0, reason.Bounds.Height), form);
            point.Should().NotBeNull();
            point!.Value.Y.Should().BeInRange(reason.Bounds.Height, form.Bounds.Height);
            var submit = form.GetVisualDescendants().OfType<Button>()
                .Single(button => button.Classes.Contains("primary"));
            submit.TranslatePoint(new Point(0, submit.Bounds.Height), form)!.Value.Y.Should()
                .BeInRange(submit.Bounds.Height, form.Bounds.Height);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task FocusDiagram_ExpandsWithinSamePage_PreservesInspectorAndRestoresTable()
    {
        // Arrange
        await using var container = DispatchServices.Create();
        await using var scope = container.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<DeskViewModel>();
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var shell = window.GetVisualDescendants().OfType<AppShell>().Single();
            var plot = window.GetVisualDescendants().OfType<TrainDiagram>().Single();
            var table = window.GetVisualDescendants().OfType<RunTable>().Single();
            var height = plot.Bounds.Height;
            var page = desk.Inspector.Current.CurrentPageId;

            // Act
            desk.Schedule.ExpandCommand.Execute(null);
            window.UpdateLayout();

            // Assert
            plot.Bounds.Height.Should().BeGreaterThan(height + 120);
            table.IsEffectivelyVisible.Should().BeFalse();
            shell.IsFooterEffectivelyVisible.Should().BeFalse();
            desk.Schedule.ExpandCommand.Execute(null);
            window.UpdateLayout();
            table.IsEffectivelyVisible.Should().BeTrue();
            shell.IsFooterEffectivelyVisible.Should().BeTrue();
            desk.Inspector.Current.CurrentPageId.Should().Be(page);
        }
        finally
        {
            window.Close();
        }
    }
}
