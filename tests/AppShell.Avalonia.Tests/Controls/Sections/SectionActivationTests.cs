namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class SectionActivationTests
{
    [AvaloniaFact]
    public async Task LazySection_CreatesRootOnFirstSelectionAndRetainsItAcrossVisits()
    {
        // Arrange
        var creations = 0;
        var section = new ShellSection
        {
            Id = "lazy",
            Header = "Lazy section",
            RootPageRequest = new ShellPageRequest(_ =>
            {
                creations++;
                return ValueTask.FromResult(new ShellPageContent("lazy root"));
            })
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);

        // Assert
        fixture.Shell.NavigationItems.Select(item => item.Section.Header).Should().Equal("Main", "Lazy section");
        creations.Should().Be(0);
        section.NavigationStack.Should().BeEmpty();

        // Act
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"))).Should()
            .Be(NavigationResult.Completed);
        var page = section.CurrentPage;
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"))).Should()
            .Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"))).Should()
            .Be(NavigationResult.Completed);

        // Assert
        creations.Should().Be(1);
        section.CurrentPage.Should().BeSameAs(page);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("lazy root");
    }

    [AvaloniaFact]
    public async Task LazySection_InitialSelectionStartsFactoryWithoutExplicitNavigation()
    {
        // Arrange
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var section = new ShellSection
        {
            RootPageRequest = new ShellPageRequest(_ =>
            {
                started.TrySetResult();
                return ValueTask.FromResult(new ShellPageContent("initial root"));
            })
        };

        // Act
        await using var fixture = new SectionActivationFixture(section);
        await started.Task.WaitAsync(SectionActivationFixture.Timeout);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("initial root");
    }

    [AvaloniaFact]
    public async Task LazySection_SectionRemovalCancelsFactoryAndDisposesItsLateResult()
    {
        // Arrange
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var resource = new SectionActivationTrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(cancellationToken =>
            {
                started.TrySetResult(cancellationToken);
                return new ValueTask<ShellPageContent>(finished.Task);
            })
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);
        var opening = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"));

        // Act
        CancellationToken token;
        try
        {
            token = await started.Task.WaitAsync(SectionActivationFixture.Timeout);
            fixture.Shell.Items.Remove(section);
        }
        finally
        {
            finished.TrySetResult(new ShellPageContent("discarded root", Lifetime: resource));
        }

        // Assert
        token.IsCancellationRequested.Should().BeTrue();
        (await opening.WaitAsync(SectionActivationFixture.Timeout)).Should().Be(NavigationResult.UnknownSection);
        section.NavigationStack.Should().BeEmpty();
        await resource.ReleasedTask.WaitAsync(SectionActivationFixture.Timeout);
    }
}
