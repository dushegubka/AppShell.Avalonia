namespace AppShell.Avalonia.Patchbay.Tests.Navigation;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Composition;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.ViewModels;
using global::AppShell.Avalonia.Patchbay.ViewModels.Tools;
using global::AppShell.Avalonia.Patchbay.Views;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class RackContextTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(4);

    [AvaloniaFact]
    public async Task ReplacingTheSelectedRackOrSideDoesNotKeepActionsForAHiddenPort()
    {
        // Arrange
        await using var workspace = Workspace.Create();
        var desk = workspace.Model;
        var rack = InventoryMap.Racks[4];

        // Act
        await desk.OpenRackAsync(desk.Left, rack, default).WaitAsync(_timeout);
        var selected = desk.Board.Selected;
        await desk.Left.FlipCommand.ExecuteAsync(null).WaitAsync(_timeout);

        // Assert
        selected.Rack.Should().Be(rack.Index);
        desk.Board.Selected.Rear.Should().BeTrue();
        desk.Board.Selected.Rack.Should().Be(rack.Index);
    }

    [AvaloniaFact]
    public async Task LocalLineInRightRackNeverDuplicatesTheRack()
    {
        // Arrange
        await using var workspace = Workspace.Create();
        var desk = workspace.Model;
        var origin = new PortId(1, 0, 5);
        var target = new PortId(1, 0, 8);
        desk.Board.Begin();
        desk.Board.Pick(origin);
        desk.Board.Pick(target);

        // Act
        await desk.TraceAsync(origin, default).WaitAsync(_timeout);

        // Assert
        desk.Left.Rack.Index.Should().Be(0);
        desk.Right.Rack.Index.Should().Be(1);
        desk.Active.Should().BeSameAs(desk.Right);
        desk.Board.Selected.Should().Be(target);
    }

    [AvaloniaFact]
    public async Task TraceChoosesTheCorrectFaceWhenBothEndsBelongToOneRack()
    {
        // Arrange
        await using var workspace = Workspace.Create();
        var desk = workspace.Model;
        desk.Resize(400);
        var source = new PortId(0, 0, 1);
        var rear = new PortId(0, 0, 1, true);
        desk.Board.Begin();
        desk.Board.Pick(source);
        desk.Board.Pick(rear);

        // Act
        await desk.TraceAsync(source, default).WaitAsync(_timeout);

        // Assert
        desk.Active.Rear.Should().BeTrue();
        desk.Board.Selected.Should().Be(rear);
        desk.Left.Rear.Should().NotBe(desk.Right.Rear);

        // Act
        await desk.TraceAsync(rear, default).WaitAsync(_timeout);

        // Assert
        desk.Active.Rear.Should().BeFalse();
        desk.Board.Selected.Should().Be(source);
    }

    [AvaloniaFact]
    public async Task FocusingAnEmptyPaneDoesNotPopTheOtherPanesModule()
    {
        // Arrange
        var window = new MainWindow();
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var desk = (MainViewModel)window.GetVisualDescendants().OfType<MainView>().Single().DataContext!;
            await desk.Right.OpenModuleCommand.ExecuteAsync(desk.Right.Modules[0]).WaitAsync(_timeout);

            // Act
            desk.Focus(desk.Left);
            await desk.BackCommand.ExecuteAsync(null).WaitAsync(_timeout);

            // Assert
            desk.Right.Region.Current.CurrentContent.Should().NotBeNull();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task AnOpenToolMovesToTheDockWithoutASecondModalCopy()
    {
        // Arrange
        var window = new MainWindow { Width = 570 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var desk = (MainViewModel)window.GetVisualDescendants().OfType<MainView>().Single().DataContext!;
            var show = desk.ShowCommand.ExecuteAsync(SideTool.Plan);
            Dispatcher.UIThread.RunJobs();

            // Act
            window.Width = 1380;
            Dispatcher.UIThread.RunJobs();
            await show.WaitAsync(_timeout);

            // Assert
            desk.ShowPanel.Should().BeTrue();
            desk.Panel.IsPlan.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }
}
