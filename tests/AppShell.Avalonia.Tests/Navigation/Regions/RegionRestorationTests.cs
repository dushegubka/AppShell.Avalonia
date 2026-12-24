namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Navigation.State;

public sealed class RegionRestorationTests
{
    [AvaloniaFact]
    public async Task ClearRoot_BackFromWindow_ForwardReopensInRegionOnly()
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = new NavigationRegion { ForwardLimit = 2 };
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetClearRootOnBack(host, true);
        f.Mount(reader, host);
        await reader.PushAsync(AppShellPages.RegionMessage, 23).WaitAsync(RegionFixture.Timeout);

        // Act
        (await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);

        // Assert
        reader.CanGoForward.Should().BeTrue();
        f.Root.CanGoForward.Should().BeFalse();
        (await reader.GoForwardAsync().WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(23);
        reader.CanGoForward.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Restore_RegionWithDeclaredRoot_KeepsRootAndRestoresDetails()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var first = new RegionFixture();
        first.Host.Content = new ContentPage();
        first.Reader.RestorationKey = "reader";
        await first.Reader.PushAsync(AppShellPages.RegionMessage, 100).WaitAsync(RegionFixture.Timeout);
        var saved = await first.Window.Session.CaptureAsync(codec).WaitAsync(RegionFixture.Timeout);
        await using var next = new RegionFixture();
        var root = new ContentPage();
        next.Host.Content = root;
        next.Reader.RestorationKey = "reader";
        next.Window.Session.RegisterRestorablePages();

        // Act
        var result = await next.Window.Session.RestoreAsync(saved, codec).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Completed);
        next.Host.StackDepth.Should().Be(2);
        next.Host.NavigationStack[0].Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task Restore_NamedRegionOnly_RecreatesStackWithoutServices()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var original = new RegionFixture();
        original.Reader.RestorationKey = "reader";
        await original.Reader.PushAsync(AppShellPages.RegionMessage, 42).WaitAsync(RegionFixture.Timeout);
        var state = await original.Window.Session.CaptureAsync(codec).WaitAsync(RegionFixture.Timeout);
        await using var next = new RegionFixture();
        next.Reader.RestorationKey = "reader";
        next.Window.Session.RegisterRestorablePages();

        // Act
        var result = await next.Window.Session.RestoreAsync(state, codec).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Completed);
        next.Host.StackDepth.Should().Be(1);
        var viewModel = next.Host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which;
        viewModel.Number.Should().Be(42);
        viewModel.Navigation.Should().BeSameAs(next.Reader);
        next.Window.Section.StackDepth.Should().Be(1);
    }
}
