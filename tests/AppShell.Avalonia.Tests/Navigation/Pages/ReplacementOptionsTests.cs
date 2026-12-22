namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class ReplacementOptionsTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InvalidPolicy_RejectsBeforeFactoryOrHostWait(bool reuse)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        await using var region = new NavigationRegion { MaxPendingNavigations = 0 };
        var options = new PageOptions
        {
            Key = new ShellPageKey(12),
            Reuse = reuse ? (ShellPageReuse)123 : ShellPageReuse.AlwaysPush,
            DuplicatePolicy = reuse ? ShellPageDuplicatePolicy.Allow : (ShellPageDuplicatePolicy)123
        };
        var created = false;
        var request = new ShellPageRequest(_ =>
        {
            created = true;
            return ValueTask.FromResult(new ShellPageContent("unexpected"));
        }) { Options = options };

        // Act
        Func<Task> direct = () => f.Session.Navigation.PushAsync(request).WaitAsync(PageScopeNavigationFixture.Timeout);
        Func<Task> unbound = () => region.PushViewModelAsync(new object(), options)
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await direct.Should().ThrowAsync<ArgumentOutOfRangeException>();
        await unbound.Should().ThrowAsync<ArgumentOutOfRangeException>();
        created.Should().BeFalse();
        f.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Replace_WithReuse_RejectsBeforeSectionChangeOrFactory(bool entireStack)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var original = nav.Current;
        var created = false;
        var options = PageOptions.ReuseExisting(42) with { Section = new ShellSectionId("other") };
        var request = new ShellPageRequest(_ =>
        {
            created = true;
            return ValueTask.FromResult(new ShellPageContent("wrong"));
        }) { Options = options };

        // Act
        Func<Task> replace = () => (entireStack ? nav.ReplaceStackAsync(request) : nav.ReplaceAsync(request))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await replace.Should().ThrowAsync<ArgumentException>();
        created.Should().BeFalse();
        nav.Current.Should().BeSameAs(original);
        f.OtherSection.StackDepth.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Replace_WithTypedAddress_RejectsReuseBeforeOpening(bool entireStack)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var root = f.Section.CurrentPage;
        var options = PageOptions.ReuseExisting(42);

        // Act
        Func<Task> replace = () => (entireStack
            ? nav.ReplaceStackAsync(AppShellPages.RegionMessage, 42, options)
            : nav.ReplaceAsync(AppShellPages.RegionMessage, 42, options)).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await replace.Should().ThrowAsync<ArgumentException>();
        f.Section.CurrentPage.Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task Replace_UnattachedRegion_ValidatesOptionsBeforeWaitingForTheHost()
    {
        // Arrange
        await using var region = new NavigationRegion { MaxPendingNavigations = 0 };
        var options = PageOptions.ReuseExisting(1);
        var request = new ShellPageRequest("detail") { Options = options };
        var target = ShellPageTarget.ForRegistration<object>();

        // Act
        var direct =
            region.Awaiting(owner => owner.ReplaceAsync(request).WaitAsync(PageScopeNavigationFixture.Timeout));
        var typed = region.Awaiting(owner =>
            owner.ReplaceStackAsync(target, options).WaitAsync(PageScopeNavigationFixture.Timeout));

        // Assert
        await direct.Should().ThrowAsync<ArgumentException>();
        await typed.Should().ThrowAsync<ArgumentException>();
    }
}
