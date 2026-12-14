namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;

public sealed class NavigationRegionTests
{
    [AvaloniaFact]
    public async Task ReplaceStack_AttachmentOpen_BackClearsOnlyReader()
    {
        // Arrange
        await using var f = new RegionFixture();
        AppShell.SetClearRootOnBack(f.Host, true);
        var mail = f.Window.Section.CurrentPage;
        await f.Reader.PushAsync(new ShellPageRequest("first")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("attachment")).WaitAsync(RegionFixture.Timeout);

        // Act
        var opened = await f.Reader.ReplaceStackAsync(new ShellPageRequest("second")).WaitAsync(RegionFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(1);
        f.Root.CanGoBack.Should().BeTrue();
        (await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(0);
        f.Root.CanGoBack.Should().BeFalse();
        f.Window.Section.CurrentPage.Should().BeSameAs(mail);
        (await f.Root.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaFact]
    public async Task Back_DeepestActiveRegion_BubblesOnlyWhenEmpty()
    {
        // Arrange
        await using var f = new RegionFixture();
        var nested = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, nested);
        await f.Reader.PushAsync(new ShellPageRequest("mail")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest(host)).WaitAsync(RegionFixture.Timeout);
        await nested.PushAsync(new ShellPageRequest("preview")).WaitAsync(RegionFixture.Timeout);
        await nested.PushAsync(new ShellPageRequest("details")).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        nested.Parent.Should().BeSameAs(f.Reader);
        nested.Root.Should().BeSameAs(f.Reader.Root);
        host.StackDepth.Should().Be(1);
        f.Host.StackDepth.Should().Be(2);
        (await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(1);
        f.Root.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Back_InactivePush_DoesNotStealPriority()
    {
        // Arrange
        await using var f = new RegionFixture();
        var other = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        f.Mount(other, host);
        await f.Reader.PushAsync(new ShellPageRequest("mail")).WaitAsync(RegionFixture.Timeout);
        await other.PushAsync(new ShellPageRequest("feed")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("attachment")).WaitAsync(RegionFixture.Timeout);
        await other.PushAsync(new ShellPageRequest("update")
        {
            Options = new ShellPageOptions { ActivateRegion = false }
        }).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(1);
        host.StackDepth.Should().Be(2);
        other.Activate();
        (await f.Root.GoBackAsync()).Should().Be(NavigationResult.Completed);
        host.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Push_BeforeAttachment_WaitsAndSupportsCancellation()
    {
        // Arrange
        await using var f = new RegionFixture();
        var region = new NavigationRegion();
        using var cancel = new CancellationTokenSource();
        var abandoned = region.PushAsync(new ShellPageRequest("abandoned"), cancel.Token);
        cancel.Cancel();
        var opening = region.PushAsync(new ShellPageRequest("first"));
        var host = new NavigationPage { PageTransition = null };

        // Act
        f.Mount(region, host);

        // Assert
        Func<Task> wait = () => abandoned.WaitAsync(RegionFixture.Timeout);
        await wait.Should().ThrowAsync<OperationCanceledException>();
        (await opening.WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        host.StackDepth.Should().Be(1);
        region.Current.CurrentContent.Should().Be("first");
    }
}
