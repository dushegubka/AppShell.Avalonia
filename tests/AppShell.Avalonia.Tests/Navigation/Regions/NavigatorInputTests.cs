namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class NavigatorInputTests
{
    [AvaloniaFact]
    public async Task PushViewModel_BoxedAddress_DoesNotOpenAPlaceholder()
    {
        // Arrange
        await using var f = new RegionFixture();
        object address = AppShellPages.RegionMessage;
        var navigator = f.Reader;

        // Act
        Func<Task> open = () => navigator.PushViewModelAsync(address).WaitAsync(RegionFixture.Timeout);

        // Assert
        await open.Should().ThrowAsync<ArgumentException>();
        f.Host.StackDepth.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_FactoryReturnsNestedMetadata_PreservesTheOriginalStack()
    {
        // Arrange
        await using var f = new RegionFixture();
        await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest("two"));
        var original = f.Host.NavigationStack;
        var request = new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(new ShellPageContent("not a viewModel"))));
        var navigator = f.Reader;

        // Act
        Func<Task> replace = () => navigator.ReplaceStackAsync(request).WaitAsync(RegionFixture.Timeout);

        // Assert
        await replace.Should().ThrowAsync<ArgumentException>();
        f.Host.NavigationStack.Should().Equal(original);
    }

    [AvaloniaFact]
    public async Task PushViewModel_PreparedContent_PreservesTheLeaveRule()
    {
        // Arrange
        await using var f = new RegionFixture();
        var navigator = f.Reader;
        var content = new ShellPageContent("draft", CanLeaveAsync: _ => ValueTask.FromResult(false));

        // Act
        Func<Task> wrong = () => navigator.PushViewModelAsync(content).WaitAsync(RegionFixture.Timeout);

        // Assert
        await wrong.Should().ThrowAsync<ArgumentException>();
        f.Host.StackDepth.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task ReuseExisting_WhileReturningToMatchingKey_PreservesOriginalInstance()
    {
        // Arrange
        await using var f = new RegionFixture();
        var original = new object();
        var options = PageOptions.ReuseExisting(24);
        await f.Reader.PushViewModelAsync(original, options).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushViewModelAsync("other");

        // Act
        var opened = await f.Reader.PushViewModelAsync(new object(), options).WaitAsync(RegionFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        f.Reader.Current.CurrentContent.Should().BeSameAs(original);
        f.Host.StackDepth.Should().Be(1);
    }
}
