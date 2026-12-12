namespace AppShell.Avalonia.Tests.Navigation.Guards;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Guards.Support;

public sealed class PageLeaveCommandTests
{
    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task Back_WithPendingBoundCommand_WaitsAndHonorsDecision(bool useShellBack, bool leave)
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        Task back = useShellBack ? fixture.Session.Navigation.GoBackAsync() : fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);

        // Assert
        back.IsCompleted.Should().BeFalse();
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);

        // Act
        answer(leave);
        await back;

        // Assert
        fixture.Section.CurrentPage.Should().BeSameAs(leave ? fixture.Root : fixture.Editor);
        command.ExecutionCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task SelectSectionAsync_WithBoundCommand_LeavesActiveTabUntilAllowed()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);
        var other = new ShellSectionId("other");

        // Act
        var rejected = fixture.Session.Navigation.SelectSectionAsync(other);
        var deny = await command.GetAnswerAsync(rejected);
        deny(false);

        // Assert
        (await rejected).Should().Be(NavigationResult.Rejected);
        fixture.Shell.ActiveItem.Should().BeSameAs(fixture.Section);

        // Act
        var accepted = fixture.Session.Navigation.SelectSectionAsync(other);
        var allow = await command.GetAnswerAsync(accepted);
        allow(true);

        // Assert
        (await accepted).Should().Be(NavigationResult.Completed);
        fixture.Shell.ActiveItem.Should().BeSameAs(fixture.Other);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task GoBackAsync_WithoutDeferral_RequiresExplicitPermission(bool canExecute, bool allow)
    {
        // Arrange
        var invocations = 0;
        var command = new TestCommand(request =>
        {
            invocations++;
            if (allow)
            {
                request.Allow();
            }
        }, canExecute);
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var result = await fixture.Session.Navigation.GoBackAsync();

        // Assert
        result.Should().Be(allow ? NavigationResult.Completed : NavigationResult.Rejected);
        invocations.Should().Be(canExecute ? 1 : 0);
        fixture.Section.CurrentPage.Should().BeSameAs(allow ? fixture.Root : fixture.Editor);
    }
}
