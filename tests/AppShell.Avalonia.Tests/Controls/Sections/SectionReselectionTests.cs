namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class SectionReselectionTests
{
    [AvaloniaFact]
    public async Task Reselect_ExplicitActivationResetsTheStackThenCanRunRootCommand()
    {
        // Arrange
        var section = SectionActivationFixture.EagerSection();
        var command = new CountingCommand();
        section.ResetOnReselect = true;
        section.ReselectCommand = command;
        section.ReselectCommandParameter = "root";
        await using var fixture = new SectionActivationFixture(section);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("detail"));

        // Act
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        section.NavigationStack.Should().HaveCount(2);
        command.Parameters.Should().BeEmpty();

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        section.NavigationStack.Should().HaveCount(1);
        command.Parameters.Should().BeEmpty();

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        command.Parameters.Should().Equal("root");
    }

    [AvaloniaFact]
    public async Task Reselect_NativeTabClickInvokesCommandOnce()
    {
        // Arrange
        var section = SectionActivationFixture.EagerSection();
        var command = new CountingCommand();
        section.ReselectCommand = command;
        await using var fixture = new SectionActivationFixture(section);
        fixture.Window.UpdateLayout();
        var tab = fixture.Shell.ContainerFromIndex(0)!;
        var position = tab.TranslatePoint(new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2), fixture.Window)!
            .Value;

        // Act
        fixture.Window.MouseDown(position, MouseButton.Left);
        fixture.Window.MouseUp(position, MouseButton.Left);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        command.Parameters.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task Reselect_FirstReleaseTriggeredSelectionDoesNotResetTheDestinationStack()
    {
        // Arrange
        var main = SectionActivationFixture.EagerSection();
        var other = new ShellSection
        {
            Id = "other",
            Content = new ContentPage { Content = "other root" },
            PageTransition = null,
            ResetOnReselect = true
        };
        await using var fixture = new SectionActivationFixture(main, other);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("other details"));
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded main", CanLeaveAsync: static _ => ValueTask.FromResult(true)))));
        fixture.Window.UpdateLayout();
        var tab = fixture.Shell.ContainerFromIndex(1)!;
        tab.SetValue(InputElement.IsHoldWithMouseEnabledProperty, true);
        var position = tab.TranslatePoint(new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2), fixture.Window)!
            .Value;

        // Act
        fixture.Window.MouseDown(position, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        var selectedBeforeRelease = fixture.Shell.SelectedSection;
        fixture.Window.MouseUp(position, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        // Assert
        selectedBeforeRelease.Should().BeSameAs(main);
        fixture.Shell.SelectedSection.Should().BeSameAs(other);
        other.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Reselect_ResetRespectsLeaveGuard()
    {
        // Arrange
        var section = SectionActivationFixture.EagerSection();
        section.ResetOnReselect = true;
        var command = new CountingCommand();
        section.ReselectCommand = command;
        await using var fixture = new SectionActivationFixture(section);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded editor", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("guarded editor");
        command.Parameters.Should().BeEmpty();
    }
}
