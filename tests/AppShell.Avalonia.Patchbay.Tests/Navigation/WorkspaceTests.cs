namespace AppShell.Avalonia.Patchbay.Tests.Navigation;

using AwesomeAssertions;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.ViewModels;
using global::AppShell.Avalonia.Patchbay.Views;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Patchbay.ViewModels.Racks;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

public sealed class WorkspaceTests
{
    [AvaloniaFact]
    public void FirstFrameHasBothRacksAndNoVisibleSectionStrip()
    {
        // Arrange
        var window = new MainWindow();

        // Act
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var controls = window.GetVisualDescendants().OfType<Control>().ToArray();

            // Assert
            controls.OfType<Button>().Count(button => button.IsEffectivelyVisible &&
                                                      button.DataContext is PortViewModel && button.Bounds.Width > 0)
                .Should().Be(64);
            controls.OfType<TabItem>().Should().NotContain(tab => tab.IsEffectivelyVisible && tab.Bounds.Height > 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task BackReturnsOnlyInTheLastUsedRackAndPreservesLooseEnds()
    {
        // Arrange
        var window = new MainWindow();
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var desk = (MainViewModel)window.GetVisualDescendants().OfType<MainView>().Single().DataContext!;
            desk.Board.Begin();
            desk.Board.Pick(new PortId(0, 0, 1));
            await desk.Left.OpenModuleCommand.ExecuteAsync(desk.Left.Modules[0]).WaitAsync(TimeSpan.FromSeconds(4));
            var previous = desk.Left.Region.Current.CurrentContent;
            await desk.Right.OpenMapCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(4));

            // Act
            await desk.BackCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(4));
            Dispatcher.UIThread.RunJobs();

            // Assert
            previous.Should().NotBeNull();
            desk.Left.Region.Current.CurrentContent.Should().BeSameAs(previous);
            desk.Right.Region.Current.CurrentContent.Should().BeNull();
            desk.Board.Drafts.Should().HaveCount(1);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CompactLayoutKeepsWorkingEndAndSelectionWhenExpandedAgain()
    {
        // Arrange
        var window = new MainWindow { Width = 1440 };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            var desk = (MainViewModel)window.GetVisualDescendants().OfType<MainView>().Single().DataContext!;
            var source = new PortId(0, 0, 1);
            desk.Board.Begin();
            desk.Board.Pick(source);

            // Act
            window.Width = 420;
            Dispatcher.UIThread.RunJobs();
            var compact = desk.Compact;
            window.Width = 1440;
            Dispatcher.UIThread.RunJobs();

            // Assert
            compact.Should().BeTrue();
            desk.Compact.Should().BeFalse();
            desk.Board.Active!.Source.Should().Be(source);
        }
        finally
        {
            window.Close();
        }
    }
}
