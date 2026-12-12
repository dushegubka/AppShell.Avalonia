namespace AppShell.Avalonia.Tests.Navigation.Guards;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Guards.Support;

public sealed class PageLeaveConcurrencyTests
{
    [AvaloniaFact]
    public async Task SelectSectionAsync_WhileNativeBackAwaitsCommand_DoesNotPromptAgain()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);
        var back = fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);

        // Act
        var select = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Assert
        try
        {
            (await Task.WhenAny(select, command.NextInvocation)).Should().BeSameAs(select);
            (await select).Should().Be(NavigationResult.Rejected);
            command.ExecutionCount.Should().Be(1);
            fixture.Shell.ActiveItem.Should().BeSameAs(fixture.Section);
        }
        finally
        {
            answer(false);
        }

        await back;
    }

    [AvaloniaFact]
    public async Task Back_WhenFactoryGuardRejects_SkipsBoundCommand()
    {
        // Arrange
        var invocations = 0;
        var command = new TestCommand(request =>
        {
            invocations++;
            request.Allow();
        });
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(fixture.Editor, CanLeaveAsync: _ => ValueTask.FromResult(false)))));

        // Act
        var removed = await fixture.Section.PopAsync();

        // Assert
        removed.Should().BeNull();
        invocations.Should().Be(0);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
    }

    [AvaloniaFact]
    public async Task ResetSectionAsync_InactivePageAndSessionEnds_CancelsDeferral()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);
        var select = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        (await command.GetAnswerAsync(select))(true);
        await select;

        // Act
        var reset = fixture.Session.Navigation.ResetSectionAsync(new ShellSectionId("docs"));
        var answer = await command.GetAnswerAsync(reset);
        await fixture.Session.DisposeAsync();

        // Assert
        try
        {
            command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
            (await reset).Should().Be(NavigationResult.HostUnavailable);
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
        }
        finally
        {
            answer(false);
        }
    }

    [AvaloniaFact]
    public async Task SelectSectionAsync_WhenFactoryGuardWaitsAndPageIsPopped_SkipsStaleCommand()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        var firstCheck = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var request = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(fixture.Editor,
            CanLeaveAsync: _ =>
            {
                if (++calls != 1)
                {
                    return ValueTask.FromResult(true);
                }

                entered.SetResult();
                return new ValueTask<bool>(firstCheck.Task);
            })));
        await fixture.Session.Navigation.PushAsync(request);

        // Act
        var select = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        (await Task.WhenAny(entered.Task, select)).Should().BeSameAs(entered.Task);
        var back = fixture.Section.PopAsync();
        (await command.GetAnswerAsync(back))(true);
        await back;
        firstCheck.SetResult(true);

        // Assert
        (await Task.WhenAny(select, command.NextInvocation)).Should().BeSameAs(select);
        (await select).Should().Be(NavigationResult.Rejected);
        command.ExecutionCount.Should().Be(1);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Root);
    }
}
