namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class SectionReactivationTests
{
    [AvaloniaFact]
    public async Task LazySection_ReaddingSectionCreatesANewRootAfterOwnedRootWasReleased()
    {
        // Arrange
        var creations = 0;
        var firstLifetime = new SectionActivationTrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(_ => ValueTask.FromResult(
                new ShellPageContent(++creations, Lifetime: creations == 1 ? firstLifetime : null)))
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);
        var id = new ShellSectionId("lazy");
        await fixture.Session.Navigation.SelectSectionAsync(id);
        var first = section.CurrentPage;

        // Act
        fixture.Shell.Items.Remove(section);
        await fixture.Session.WhenPagesReleasedAsync();
        fixture.Shell.Items.Add(section);
        await fixture.Session.Navigation.SelectSectionAsync(id);

        // Assert
        firstLifetime.Released.Should().BeTrue();
        creations.Should().Be(2);
        section.CurrentPage.Should().NotBeSameAs(first);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task LazySection_ReaddingSectionDoesNotRestoreItsRemovedModal()
    {
        // Arrange
        var section = new ShellSection
        {
            Id = "lazy",
            ModalTransition = null,
            RootPageRequest = new ShellPageRequest("lazy root")
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);
        var id = new ShellSectionId("lazy");
        await fixture.Session.Navigation.SelectSectionAsync(id);
        await section.PushModalAsync(new ContentPage { Content = "old modal" });
        var modalOwner = (await fixture.Session.Navigation.GetCurrentPageScopeAsync())!;

        // Act
        fixture.Shell.Items.Remove(section);
        fixture.Shell.Items.Add(section);
        (await fixture.Session.Navigation.SelectSectionAsync(id)).Should().Be(NavigationResult.Completed);

        // Assert
        section.ModalStack.Should().BeEmpty();
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("lazy root");
        (await modalOwner.Toasts.ShowAsync("late toast").WaitAsync(SectionActivationFixture.Timeout)).Should()
            .Be(global::AppShell.Avalonia.Overlays.Results.OverlayDismissal.OwnerClosed);
    }

    [AvaloniaFact]
    public async Task LazySection_ReaddingSectionStartsWithoutAwaitingItsCancelledFactory()
    {
        // Arrange
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var obsolete = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var oldLifetime = new SectionActivationTrackingLifetime();
        var attempts = 0;
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(token =>
            {
                if (++attempts == 1)
                {
                    started.TrySetResult(token);
                    return new ValueTask<ShellPageContent>(obsolete.Task);
                }

                return ValueTask.FromResult(new ShellPageContent("new root"));
            })
        };
        await using var fixture = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);

        // Act
        fixture.Shell.SelectItemCommand.Execute(section);
        var firstToken = await started.Task.WaitAsync(SectionActivationFixture.Timeout);
        try
        {
            fixture.Shell.Items.Remove(section);
            fixture.Shell.Items.Add(section);
            var outcome = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"))
                .WaitAsync(SectionActivationFixture.Timeout);

            // Assert
            outcome.Should().Be(NavigationResult.Completed);
            fixture.Session.Navigation.Current.CurrentContent.Should().Be("new root");
        }
        finally
        {
            obsolete.TrySetResult(new ShellPageContent("obsolete root", Lifetime: oldLifetime));
        }

        await oldLifetime.ReleasedTask.WaitAsync(SectionActivationFixture.Timeout);
        firstToken.IsCancellationRequested.Should().BeTrue();
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("new root");
    }
}
