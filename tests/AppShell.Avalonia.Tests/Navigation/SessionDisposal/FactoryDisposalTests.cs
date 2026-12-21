namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class FactoryDisposalTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dispose_FromOwnFactory_RejectsBeforeClosingAndAllowsAnotherWindow(bool lazyRoot)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var session = f.Session;
        var navigation = session.Navigation;
        Exception? failure = null;
        var request = new ShellPageRequest(async token =>
        {
            await Task.Yield();
            await new AppShellSession().DisposeAsync();
            failure = await TryDisposeAsync(session);
            token.ThrowIfCancellationRequested();
            return new ShellPageContent("ready");
        });

        // Act
        NavigationResult result;
        if (lazyRoot)
        {
            f.Shell.Items.Add(new ShellSection { Id = "factory", RootPageRequest = request });
            result = await navigation.SelectSectionAsync(new ShellSectionId("factory")).WaitAsync(_timeout);
        }
        else
        {
            result = await navigation.PushAsync(request).WaitAsync(_timeout);
        }

        // Assert
        failure.Should().BeOfType<InvalidOperationException>();
        result.Should().Be(NavigationResult.Completed);
        navigation.Current.CurrentContent.Should().Be("ready");
        (await navigation.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task Dispose_WindowFromRegionFactory_LeavesWindowAndRegionUsable()
    {
        // Arrange
        await using var f = new RegionFixture();
        var owner = f.Window.Session;
        Exception? failure = null;
        var request = new ShellPageRequest(async _ =>
        {
            failure = await TryDisposeAsync(owner);
            return new ShellPageContent("mail");
        });

        // Act
        var opened = await f.Reader.PushAsync(request).WaitAsync(_timeout);

        // Assert
        failure.Should().BeOfType<InvalidOperationException>();
        opened.Should().Be(NavigationResult.Completed);
        f.Reader.Root.Should().BeSameAs(f.Root);
    }

    private static async Task<Exception?> TryDisposeAsync(AppShellSession session)
    {
        try
        {
            var close = session.DisposeAsync();
            // Let the factory return even if shutdown is waiting for it.
            if (close.IsCompleted)
            {
                await close;
            }

            return null;
        }
        catch (InvalidOperationException error)
        {
            return error;
        }
    }
}
