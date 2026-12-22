namespace AppShell.Avalonia.Tests.Controls;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class SessionAttachmentTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SwitchOwner_AlreadyInAnotherWindow_PreservesBindingsAndOperations(bool shell)
    {
        // Arrange
        await using var first = new PageScopeNavigationFixture();
        await using var second = new PageScopeNavigationFixture();
        Action change = shell
            ? () => first.Shell.Session = second.Session
            : () => first.Host.Session = second.Session;

        // Act
        var error = Record.Exception(change);

        // Assert
        error.Should().BeOfType<InvalidOperationException>();
        first.Shell.Session.Should().BeSameAs(first.Session);
        first.Host.Session.Should().BeSameAs(first.Session);
        first.Shell.ShellNavigation.Should().BeSameAs(first.Session.Navigation);
        var opened = await first.Shell.ShellNavigation.PushAsync(new ShellPageRequest("detail"))
            .WaitAsync(PageScopeNavigationFixture.Timeout);
        opened.Should().Be(NavigationResult.Completed);
        first.Section.StackDepth.Should().Be(2);
        second.Section.StackDepth.Should().Be(1);
    }
}
