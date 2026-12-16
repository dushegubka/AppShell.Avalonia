namespace AppShell.Avalonia.Patchbay.Tests.Navigation;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.ViewModels;
using global::AppShell.Avalonia.Patchbay.ViewModels.Tools;
using global::AppShell.Avalonia.Patchbay.Views;
using global::AppShell.Avalonia.Patchbay.Views.Tools;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class InspectorLayoutTests
{
    [AvaloniaFact]
    public void RemoteRackLabelHasRoomBesideZoomOnSmallPhones()
    {
        // Arrange
        var window = new MainWindow { Width = 360, Height = 640 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var view = window.GetVisualDescendants().OfType<MainView>().Single();
            var desk = (MainViewModel)view.DataContext!;

            // Act
            var remote = view.GetVisualDescendants().OfType<Button>().Single(button =>
                button.IsEffectivelyVisible && button.Command == desk.Panel.TraceCommand);

            // Assert
            remote.Content.Should().Be(desk.Board.Info.RemoteRack);
            (remote.Bounds.Width - remote.Padding.Left - remote.Padding.Right).Should().BeGreaterThanOrEqualTo(40);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1024, 600)]
    [InlineData(360, 640)]
    public async Task ModalInspectorKeepsBothActionsInsideTheVisibleWindow(int width, int height)
    {
        // Arrange
        var window = new MainWindow { Width = width, Height = height };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var view = window.GetVisualDescendants().OfType<MainView>().Single();
            var desk = (MainViewModel)view.DataContext!;

            // Act
            var shown = desk.ShowCommand.ExecuteAsync(SideTool.Inspector);
            var tools = await AwaitPanelAsync(window);

            // Assert
            // A sheet is translated while opening. Its scroll viewport is the fixed clipping boundary.
            var scroll = tools.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault();
            Visual boundary = scroll is null ? window : scroll;
            var available = scroll?.Viewport.Height ?? window.Bounds.Height;
            available.Should().BeInRange(1, window.Bounds.Height);
            if (width == 360)
            {
                scroll.Should().NotBeNull();
                tools.GetVisualAncestors().OfType<DrawerPage>().Single().IsOpen.Should().BeTrue();
                scroll!.Offset.Y.Should().Be(0);
            }

            var actions = tools.GetVisualDescendants().OfType<Button>().Where(button =>
                button.Command == desk.Panel.CutCommand || button.Command == desk.Panel.MoveCommand).ToArray();
            actions.Length.Should().Be(2);
            foreach (var button in actions)
            {
                var origin = button.TranslatePoint(default, boundary);
                origin.HasValue.Should().BeTrue();
                var y = origin.GetValueOrDefault().Y;
                y.Should().BeGreaterThanOrEqualTo(0);
                (y + button.Bounds.Height).Should().BeLessThanOrEqualTo(available);
            }

            desk.ClosePanel();
            await shown.WaitAsync(TimeSpan.FromSeconds(4));
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task<ToolPanel> AwaitPanelAsync(Window window)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        while (true)
        {
            timeout.Token.ThrowIfCancellationRequested();
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            var view = window.GetVisualDescendants().OfType<ToolPanel>()
                .SingleOrDefault(item => item.IsEffectivelyVisible && item.Bounds.Height > 0);
            if (view is null)
            {
                continue;
            }

            var drawer = view.GetVisualAncestors().OfType<DrawerPage>().FirstOrDefault();
            if (drawer is null || drawer.IsOpen)
            {
                return view;
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(560)]
    [InlineData(748)]
    [InlineData(970)]
    public void ConnectedPortActionsStayWithinThePanelBeforeAnyScrolling(int height)
    {
        // Arrange
        var window = new MainWindow { Width = 1280, Height = height };

        // Act
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var panel = window.GetVisualDescendants().OfType<ToolPanel>().Single(view => view.IsEffectivelyVisible);
            var model = (SidePanelViewModel)panel.DataContext!;
            var actions = panel.GetVisualDescendants().OfType<Button>()
                .Where(button => button.Command == model.CutCommand || button.Command == model.MoveCommand).ToArray();

            // Assert
            actions.Length.Should().Be(2);
            foreach (var button in actions)
            {
                var position = button.TranslatePoint(default, panel);
                position.Should().NotBeNull();
                button.IsEffectivelyVisible.Should().BeTrue();
                button.Bounds.Height.Should().BeGreaterThanOrEqualTo(40);
                position.GetValueOrDefault().Y.Should().BeGreaterThanOrEqualTo(0);
                (position.GetValueOrDefault().Y + button.Bounds.Height).Should()
                    .BeLessThanOrEqualTo(panel.Bounds.Height);
            }
        }
        finally
        {
            window.Close();
        }
    }
}
