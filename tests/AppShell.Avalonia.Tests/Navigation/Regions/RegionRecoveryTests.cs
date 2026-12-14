namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Lifecycle;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class RegionRecoveryTests
{
    [AvaloniaFact]
    public async Task Reattach_NestedHost_RestoresLifecycleAndChildPriority()
    {
        // Arrange
        await using var f = new RegionFixture();
        var hidden = new ContentPage();
        var lifecycle = new ShellLifecycle();
        AppShell.SetLifecycle(hidden, lifecycle);
        await f.Reader.PushAsync(new ShellPageRequest(hidden)).WaitAsync(RegionFixture.Timeout);
        var child = new NavigationRegion();
        var childHost = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(childHost, child);
        var owner = new ContentPage { Content = new Grid { Children = { childHost } } };
        await f.Reader.PushAsync(new ShellPageRequest(owner));
        await child.PushViewModelAsync("a").WaitAsync(RegionFixture.Timeout);
        await child.PushViewModelAsync("b");

        // Act
        f.Layout.Children.Remove(f.Host);
        var next = new NavigationPage { PageTransition = null };
        f.Mount(f.Reader, next);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);

        // Assert
        next.NavigationStack.Should().Equal(hidden, owner);
        next.IsNavigating.Should().BeFalse();
        childHost.IsAttachedToVisualTree().Should().BeTrue();
        childHost.IsEffectivelyVisible.Should().BeTrue();
        child.CanGoBack.Should().BeTrue();
        child.Current.CurrentContent.Should().Be("b");
        lifecycle.State.IsSectionSelected.Should().BeTrue();
        lifecycle.IsRemoved.Should().BeFalse();
        childHost.StackDepth.Should().Be(2);
        (await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        childHost.StackDepth.Should().Be(1);
        next.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Reattach_PendingResult_CanCompleteOnNewHost()
    {
        // Arrange
        await using var f = new RegionFixture();
        await f.Reader.PushViewModelAsync("root").WaitAsync(RegionFixture.Timeout);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Host.Pushed += (_, _) => ready.TrySetResult();
        var pending = f.Reader.PushForResultAsync(AppShellPages.RegionPicker, 5);
        await ready.Task.WaitAsync(RegionFixture.Timeout);
        var picker = f.Host.CurrentPage!.DataContext.Should().BeOfType<RegionPickerViewModel>().Which;

        // Act
        f.Layout.Children.Remove(f.Host);
        var next = new NavigationPage { PageTransition = null };
        f.Mount(f.Reader, next);
        var result = await picker.Context.CompleteAsync("answer").WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        (await pending.WaitAsync(RegionFixture.Timeout)).Should()
            .BeOfType<ShellPageResult<string>.Completed>().Which.Value.Should().Be("answer");
        next.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task DeepLink_MissingRegionAfterOwnerOpens_FinishesWithoutQueueing()
    {
        // Arrange
        await using var f = new RegionFixture();
        var missing = new NavigationRegion();
        var links = new ShellDeepLinks().MapRegion("mail://inbox/{id}", AppShellPages.RegionMessage, f.Root,
            () => (missing, new ShellPageRequest("wrong template")));

        // Act
        var result = await links.OpenAsync(new Uri("mail://inbox/15")).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.HostUnavailable);
        f.Root.Current.CurrentContent.Should().Be("wrong template");
    }

    [AvaloniaFact]
    public async Task DeepLink_RegisteredRegion_RoundTripsTypedInput()
    {
        // Arrange
        await using var f = new RegionFixture();
        var links = new ShellDeepLinks().MapRegion("mail://inbox/{id}", f.Reader, AppShellPages.RegionMessage);

        // Act
        var uri = links.CreateUri(AppShellPages.RegionMessage, 74);
        var opened = await links.OpenAsync(uri).WaitAsync(RegionFixture.Timeout);

        // Assert
        uri.Should().Be(new Uri("mail://inbox/74"));
        opened.Should().Be(NavigationResult.Completed);
        f.Host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(74);
    }

    [AvaloniaFact]
    public async Task DeepLink_ForeignWindow_RefusesToNavigateEitherWindow()
    {
        // Arrange
        await using var a = new RegionFixture();
        await using var b = new RegionFixture();
        var foreign = b.Reader;
        var links = new ShellDeepLinks().MapRegion("mail://inbox/{id}", AppShellPages.RegionMessage,
            a.Root, () => (foreign, new ShellPageRequest("unrelated")));

        // Act
        var status = await links.OpenAsync(new Uri("mail://inbox/33")).WaitAsync(RegionFixture.Timeout);

        // Assert
        status.Should().Be(NavigationResult.Rejected);
        a.Window.Section.StackDepth.Should().Be(1);
        b.Host.StackDepth.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Overlay_AttachingRegionSessionToForeignWindow_RejectsHost()
    {
        // Arrange
        await using var a = new RegionFixture();
        await using var b = new RegionFixture();
        var foreign = new AppShellOverlayHost();
        a.Layout.Children.Add(foreign);
        var region = b.Reader;

        // Act
        Action attach = () => foreign.Region = region;

        // Assert
        attach.Should().Throw<InvalidOperationException>();
        foreign.HasModal.Should().BeFalse();
        b.Host.StackDepth.Should().Be(0);
    }
}
