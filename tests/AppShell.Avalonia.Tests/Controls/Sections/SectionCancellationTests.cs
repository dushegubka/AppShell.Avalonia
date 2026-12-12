namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class SectionCancellationTests
{
    [AvaloniaFact]
    public async Task LazySection_RemovalReleasesNavigationWhileFactoryFinishes()
    {
        // Arrange
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var discarded = new SectionActivationTrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(_ =>
            {
                started.TrySetResult();
                return new ValueTask<ShellPageContent>(finished.Task);
            })
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);
        var opening = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"));
        await started.Task.WaitAsync(SectionActivationFixture.Timeout);

        // Act
        try
        {
            fixture.Shell.Items.Remove(section);

            // Assert
            (await opening.WaitAsync(SectionActivationFixture.Timeout)).Should().Be(NavigationResult.UnknownSection);
            (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"))
                    .WaitAsync(SectionActivationFixture.Timeout))
                .Should().Be(NavigationResult.Completed);
            discarded.Released.Should().BeFalse();
        }
        finally
        {
            finished.TrySetResult(new ShellPageContent("late root", Lifetime: discarded));
        }

        await discarded.ReleasedTask.WaitAsync(SectionActivationFixture.Timeout);
        section.NavigationStack.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task LazySection_DetachmentBeforeQueuedPushContinuesRejectsThePush()
    {
        // Arrange
        var root = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var section = new ShellSection
        {
            RootPageRequest = new ShellPageRequest(_ => new ValueTask<ShellPageContent>(root.Task))
        };
        await using var fixture = new SectionActivationFixture(section);
        var navigation = fixture.Session.Navigation;
        navigation.Changed += (_, snapshot) =>
        {
            if (Equals(snapshot.CurrentContent, "lazy root"))
            {
                Dispatcher.UIThread.Post(() => fixture.Window.Content = null, DispatcherPriority.Send);
            }
        };
        var pushing = navigation.PushAsync(new ShellPageRequest("detail"));
        Dispatcher.UIThread.RunJobs();

        // Act
        root.TrySetResult(new ShellPageContent("lazy root"));

        // Assert
        (await pushing.WaitAsync(SectionActivationFixture.Timeout)).Should().Be(NavigationResult.HostUnavailable);
        section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task LazySection_FailedFactoryRetriesOnlyOnTheNextExplicitSelection()
    {
        // Arrange
        var attempts = 0;
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(_ => ++attempts == 1
                ? ValueTask.FromException<ShellPageContent>(new InvalidOperationException())
                : ValueTask.FromResult(new ShellPageContent("retried root")))
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);
        var failures = 0;
        fixture.Shell.NavigationFailed += (_, _) => failures++;
        var id = new ShellSectionId("lazy");

        // Act
        var first = await fixture.Session.Navigation.SelectSectionAsync(id);
        Dispatcher.UIThread.RunJobs();

        // Assert
        first.Should().Be(NavigationResult.Rejected);
        attempts.Should().Be(1);
        failures.Should().Be(1);
        section.NavigationStack.Should().BeEmpty();

        // Act
        var second = await fixture.Session.Navigation.SelectSectionAsync(id);

        // Assert
        second.Should().Be(NavigationResult.Completed);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("retried root");
    }
}
