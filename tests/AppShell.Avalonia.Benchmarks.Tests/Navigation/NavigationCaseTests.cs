namespace AppShell.Avalonia.Benchmarks.Tests.Navigation;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Benchmarks.Navigation;
using global::AppShell.Avalonia.Navigation.Contracts;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

public sealed class NavigationCaseTests
{
    [AvaloniaTheory(Timeout = 15000)]
    [InlineData((int)Mode.Native)]
    [InlineData((int)Mode.ShellBaseTabs)]
    [InlineData((int)Mode.Shell)]
    [InlineData((int)Mode.One)]
    [InlineData((int)Mode.Eight)]
    [InlineData((int)Mode.OtherWindow)]
    [InlineData((int)Mode.OtherWindowIdle)]
    public async Task Cycle_UsesRealStacksAndGuards_AndReturnsToTheSameRoot(int value)
    {
        // Arrange
        var mode = (Mode)value;
        var window = new Window { Width = 480, Height = 680 };
        var pushes = 0;
        window.Show();
        try
        {
            await using var scenario = new NavigationCase(mode, window, static _ => { }, notification =>
            {
                if (notification is PagePushed)
                {
                    pushes++;
                }
            });
            window.Content = scenario.Tabs;
            window.UpdateLayout();
            var root = scenario.Target;

            // Act
            var statuses = new List<NavigationResult>();
            foreach (var operation in Enum.GetValues<Operation>())
            {
                var result = await scenario.ExecuteAsync(operation);
                scenario.Validate(operation, result);
                statuses.Add(result);
            }

            // Assert
            statuses.Should().Equal(NavigationResult.Completed, NavigationResult.Completed,
                NavigationResult.Completed, NavigationResult.Completed, NavigationResult.Rejected,
                NavigationResult.Rejected);
            var expected = mode switch
            {
                Mode.One => 1,
                Mode.Eight => 8,
                _ => 0
            };
            pushes.Should().Be(expected);
            scenario.Target.Should().BeSameAs(root);
            scenario.Tabs.SelectedIndex.Should().Be(0);
            (scenario.Tabs is Shell).Should().Be(mode != Mode.Native);
        }
        finally
        {
            window.Close();
        }
    }
}
