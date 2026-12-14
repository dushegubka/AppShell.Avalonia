namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::Avalonia;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Events;

public sealed class RegionPresentationTests
{
    [AvaloniaFact]
    public async Task Reattach_NewNavigationPage_RetainsExactStackWithoutReleasingScopeOrPublishingPushes()
    {
        // Arrange
        await using var f = new RegionFixture();
        var first = new ContentPage();
        var second = new ContentPage();
        var lifetime = new PageScopeNavigationTrackingLifetime();
        var life = new ShellLifecycle();
        AppShell.SetLifecycle(second, life);
        await f.Reader.PushAsync(new ShellPageRequest(first)).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(second, Lifetime: lifetime))));
        var events = new List<ShellNavigationEvent>();
        using var sub = f.Reader.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        f.Layout.Children.Remove(f.Host);
        life.IsActive.Should().BeFalse();
        var replacement = new NavigationPage { PageTransition = null };
        f.Mount(f.Reader, replacement);

        // Assert
        replacement.NavigationStack.Should().Equal(first, second);
        f.Host.StackDepth.Should().Be(0);
        life.IsActive.Should().BeTrue();
        lifetime.Released.Should().BeFalse();
        events.Should().BeEmpty();
        (await f.Root.GoBackAsync()).Should().Be(NavigationResult.Completed);
        lifetime.Released.Should().BeTrue();
        replacement.CurrentPage.Should().BeSameAs(first);
    }

    [AvaloniaFact]
    public async Task PaneWidth_ResizeAtBoundary_ShowsPreviousModelsWithoutMutatingHistory()
    {
        // Arrange
        await using var f = new RegionFixture();
        var history = new ItemsControl();
        AppShell.SetPaneWidth(history, 100);
        AppShell.SetMaxPanes(history, 3);
        AppShell.SetRegionHistory(history, f.Reader);
        f.Layout.Children.Insert(0, history);
        await f.Reader.PushAsync(new ShellPageRequest("first")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("second"));
        await f.Reader.PushAsync(new ShellPageRequest("third"));
        await f.Reader.PushAsync(new ShellPageRequest("current"));
        var stack = f.Host.NavigationStack.ToArray();

        // Act
        f.Layout.Arrange(new Rect(0, 0, 199, 300));
        var compact = history.ItemsView.Count;
        f.Layout.Arrange(new Rect(0, 0, 200, 300));
        var medium = history.ItemsView.Cast<object>().ToArray();
        f.Layout.Arrange(new Rect(0, 0, 415, 300));

        // Assert
        compact.Should().Be(0);
        medium.Should().Equal("third");
        history.ItemsView.Cast<object>().Should().Equal("second", "third");
        f.Host.NavigationStack.Should().Equal(stack);
        (await f.Root.GoBackAsync()).Should().Be(NavigationResult.Completed);
        history.ItemsView.Cast<object>().Should().Equal("first", "second");
    }
}
