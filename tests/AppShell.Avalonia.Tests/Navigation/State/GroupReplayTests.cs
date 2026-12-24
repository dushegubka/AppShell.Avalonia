namespace AppShell.Avalonia.Tests.Navigation.State;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class GroupReplayTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reopen_GroupAfterLastPageReleased_SharesANewScope(bool useForward)
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().AddTransient<SharedDraft>()
            .AddAppShellGroupState<SharedDraft>().BuildServiceProvider(true);
        await using var source = new ShellWindow(services);
        await using var next = new ShellWindow(services);
        source.Section.ForwardLimit = 2;
        var options = new PageOptions { Group = new ShellPageGroup() };
        await source.Navigation.PushAsync(AppShellPages.GroupStep, options).WaitAsync(_timeout);
        await source.Navigation.PushAsync(AppShellPages.GroupStep, options).WaitAsync(_timeout);
        var original = ((GroupStepViewModel)source.Section.CurrentPage!.DataContext!).Draft;
        var codec = new IdentityCodec();
        var state = await source.Session.CaptureAsync(codec).WaitAsync(_timeout);
        await source.Navigation.GoBackAsync().WaitAsync(_timeout);
        await source.Navigation.GoBackAsync().WaitAsync(_timeout);
        await source.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        original.DisposeCount.Should().Be(1);

        // Act
        if (useForward)
        {
            await source.Navigation.GoForwardAsync().WaitAsync(_timeout);
            await source.Navigation.GoForwardAsync().WaitAsync(_timeout);
        }
        else
        {
            await next.Session.RestoreAsync(state, codec).WaitAsync(_timeout);
        }

        // Assert
        var entries = (useForward ? source : next).Section.NavigationStack;
        entries.Should().HaveCount(3);
        var first = entries[1].DataContext.Should().BeOfType<GroupStepViewModel>().Which;
        var second = entries[2].DataContext.Should().BeOfType<GroupStepViewModel>().Which;
        first.Draft.Should().BeSameAs(second.Draft);
        first.Draft.Should().NotBeSameAs(original);
    }
}
