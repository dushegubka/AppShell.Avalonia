namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::Avalonia;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Events;

public sealed class RegionPresentationTests
{
    [AvaloniaFact]
    public async Task InitialLayout_AttachesRegionWithoutAnExtraLayoutPass()
    {
        // Arrange
        await using var f = new RegionFixture();

        // Act
        var root = f.Reader.Root;

        // Assert
        root.Should().BeSameAs(f.Root);
        f.Window.Shell.TabStripPlacement.Should().Be(Dock.Bottom);
    }

    [AvaloniaFact]
    public async Task History_CompiledBindings_ProjectPreviousPagesWithConfiguredLimits()
    {
        // Arrange
        await using var f = new RegionFixture();
        var view = new HistoryView { DataContext = f.Reader };
        f.Layout.Children.Add(view);

        // Act
        await f.Reader.PushAsync(new ShellPageRequest("previous")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("current")).WaitAsync(RegionFixture.Timeout);
        view.Arrange(new Rect(0, 0, 210, 300));

        // Assert
        var list = view.Children.Should().ContainSingle().Which.Should().BeOfType<ItemsControl>().Which;
        RegionHistory.GetSource(list).Should().BeSameAs(f.Reader);
        RegionHistory.GetMinPaneWidth(list).Should().Be(105);
        RegionHistory.GetMaxVisiblePanes(list).Should().Be(3);
        list.ItemsView.Cast<object>().Should().Equal("previous");
    }

    [AvaloniaFact]
    public async Task History_PreexistingSource_IsNotReplacedOrCleared()
    {
        // Arrange
        await using var f = new RegionFixture();
        var original = new[] { "local" };
        var items = new ItemsControl { ItemsSource = original };
        f.Layout.Children.Add(items);

        // Act
        Action attach = () => RegionHistory.SetSource(items, f.Reader);

        // Assert
        attach.Should().Throw<InvalidOperationException>();
        RegionHistory.GetSource(items).Should().BeNull();
        items.ItemsSource.Should().BeSameAs(original);
        items.ClearValue(ItemsControl.ItemsSourceProperty);
        RegionHistory.SetMinPaneWidth(items, 80);
        RegionHistory.SetSource(items, f.Reader);
        await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("two")).WaitAsync(RegionFixture.Timeout);
        f.Layout.Arrange(new Rect(0, 0, 420, 300));
        items.ItemsView.Count.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task History_SourceAssignedLater_SurvivesUpdatesAndDisconnect(bool style)
    {
        // Arrange
        await using var f = new RegionFixture();
        var items = new ItemsControl();
        RegionHistory.SetMinPaneWidth(items, 80);
        RegionHistory.SetSource(items, f.Reader);
        f.Layout.Children.Add(items);
        await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("two")).WaitAsync(RegionFixture.Timeout);
        f.Layout.Arrange(new Rect(0, 0, 420, 300));
        items.ItemsView.Count.Should().Be(1);
        var own = new[] { "own" };

        // Act
        if (style)
        {
            items.SetValue(ItemsControl.ItemsSourceProperty, own, global::Avalonia.Data.BindingPriority.Style);
        }
        else
        {
            items.ItemsSource = own;
        }

        await f.Reader.PushAsync(new ShellPageRequest("three")).WaitAsync(RegionFixture.Timeout);
        items.ItemsSource.Should().BeSameAs(own);
        RegionHistory.SetSource(items, null);

        // Assert
        items.ItemsSource.Should().BeSameAs(own);
    }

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
    public async Task PaneWidth_ResizeAtBoundary_ShowsPreviousViewModelsWithoutMutatingHistory()
    {
        // Arrange
        await using var f = new RegionFixture();
        var history = new ItemsControl();
        RegionHistory.SetMinPaneWidth(history, 100);
        RegionHistory.SetMaxVisiblePanes(history, 3);
        RegionHistory.SetSource(history, f.Reader);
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

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task History_RemoveExternalValue_RefreshesWhileWidthIsUnchanged(bool styled)
    {
        // Arrange
        await using var f = new RegionFixture();
        var items = new ItemsControl();
        RegionHistory.SetMinPaneWidth(items, 80);
        RegionHistory.SetSource(items, f.Reader);
        f.Layout.Children.Add(items);
        await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("two")).WaitAsync(RegionFixture.Timeout);
        f.Layout.Arrange(new Rect(0, 0, 420, 300));
        items.ItemsView[0].Should().Be("one");
        var external = new[] { "own" };
        var layer = items.SetValue(ItemsControl.ItemsSourceProperty, external, styled
            ? global::Avalonia.Data.BindingPriority.Style
            : global::Avalonia.Data.BindingPriority.LocalValue);

        // Act
        await f.Reader.PushAsync(new ShellPageRequest("three")).WaitAsync(RegionFixture.Timeout);
        items.ItemsSource.Should().BeSameAs(external);
        if (styled)
        {
            layer!.Dispose();
        }
        else
        {
            items.ClearValue(ItemsControl.ItemsSourceProperty);
        }

        // Assert
        items.ItemsView[0].Should().Be("two");
    }

    [AvaloniaFact]
    public async Task History_ConflictWithStyle_ResumesWhenItemsSourceClears()
    {
        // Arrange
        await using var f = new RegionFixture();
        var items = new ItemsControl { ItemsSource = new[] { "own" } };
        RegionHistory.SetMinPaneWidth(items, 80);
        f.Layout.Children.Add(items);
        await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("two")).WaitAsync(RegionFixture.Timeout);
        f.Layout.Arrange(new Rect(0, 0, 420, 300));

        // Act
        using var style = items.SetValue(RegionHistory.SourceProperty, f.Reader,
            global::Avalonia.Data.BindingPriority.Style);
        items.ItemsView[0].Should().Be("own");
        items.ClearValue(ItemsControl.ItemsSourceProperty);

        // Assert
        items.ItemsView[0].Should().Be("one");
    }
}
