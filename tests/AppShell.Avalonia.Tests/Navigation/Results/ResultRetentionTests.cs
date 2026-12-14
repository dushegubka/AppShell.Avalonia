namespace AppShell.Avalonia.Tests.Navigation.Results;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class ResultRetentionTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Close_RetainedPageContext_ReleasesPageFactoryAndReturnedData(bool confirm)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var probe = new CollectionProbe();

        // Act
        var context = await OpenAndCloseAsync(fixture, probe, confirm).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        context.Input.Should().Be(17);
        var rejected = 0;
        using var listener = fixture.Session.NavigationEvents.Subscribe<NavigationRejected>(_ => rejected++);
        (await context.CancelAsync().WaitAsync(PageScopeNavigationFixture.Timeout)).Should()
            .Be(NavigationResult.Rejected);
        rejected.Should().Be(1);
        fixture.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task FactoryFailure_RetainedPageContext_DoesNotKeepWindowOrFactoryAlive()
    {
        // Arrange
        var probe = new CollectionProbe();

        // Act
        var context = await FailCreationAsync(probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        (await context.CompleteAsync(1).WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.HostUnavailable);
    }

    private static async Task<PageContext<int, int>> FailCreationAsync(CollectionProbe probe)
    {
        await using var fixture = new LifetimeWindow();
        var factoryState = new object();
        probe.Watch(factoryState);
        probe.Watch(fixture.Session.Navigation);
        probe.Watch(fixture.Window);
        PageContext<int, int>? retained = null;
        var operation = fixture.Session.Navigation.PushForResultAsync<int, int>(1, context =>
        {
            retained = context;
            GC.KeepAlive(factoryState);
            throw new InvalidOperationException();
        });
        var open = async () => await operation;
        await open.Should().ThrowAsync<InvalidOperationException>();
        retained.Should().NotBeNull();
        return retained!;
    }

    private static async Task<PageContext<int, object>> OpenAndCloseAsync(PageScopeNavigationFixture fixture,
        CollectionProbe probe, bool confirm)
    {
        var created =
            new TaskCompletionSource<PageContext<int, object>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var page = new ContentPage();
        probe.Watch(page);
        var pending = fixture.Session.Navigation.PushForResultAsync<int, object>(17, context =>
        {
            created.SetResult(context);
            return new ShellPageContent(page);
        });
        var context = await created.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        if (confirm)
        {
            var data = new object();
            probe.Watch(data);
            (await context.CompleteAsync(data)).Should().Be(NavigationResult.Completed);
            (await pending).Should().BeOfType<ShellPageResult<object>.Completed>().Which.Value.Should().BeSameAs(data);
        }
        else
        {
            (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
            (await pending).Should().BeOfType<ShellPageResult<object>.Closed>();
        }

        await fixture.Session.WhenPagesReleasedAsync();
        fixture.Window.UpdateLayout();
        return context;
    }
}
