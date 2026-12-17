namespace AppShell.Avalonia.Tests.Navigation.Back;

using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;

public sealed class SectionBackTargetTests
{
    [AvaloniaFact]
    public async Task Back_ExplicitTarget_RespectsAvailabilityAndCommitsBeforeReturning()
    {
        // Arrange
        await using var session = new AppShellSession();
        var target = new ShellSection { Id = "start", Content = new ContentPage() };
        var current = new ShellSection { Id = "work", Content = new ContentPage(), BackTarget = target };
        var shell = new AppShell { Session = session, Items = { current, target }, SelectedIndex = 0 };
        var window = new Window { Width = 600, Height = 400 };
        window.Styles.Add(new ShellTheme());
        window.Content = shell;
        window.Show();
        try
        {
            // Act
            TabbedPage.SetIsTabEnabled(target, false);
            var disabled = await session.Navigation.GoBackAsync();
            shell.SelectedSection.Should().BeSameAs(current);
            TabbedPage.SetIsTabEnabled(target, true);
            session.Navigation.CanGoBack.Should().BeTrue();
            var result = await session.Navigation.GoBackAsync();

            // Assert
            disabled.Should().Be(NavigationResult.NoHistory);
            result.Should().Be(NavigationResult.Completed);
            shell.SelectedSection.Should().BeSameAs(target);
            session.Navigation.CanGoBack.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }
}
