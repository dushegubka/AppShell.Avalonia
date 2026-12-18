namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Tests.Navigation.Regions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class RecursiveNavigationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Region_SelfDisposalKeepsParentAndCanStillNavigate()
    {
        // Arrange
        await using var f = new RegionFixture();
        var life = new ShellLifecycle();
        var result = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        life.Once(async _ =>
        {
            try
            {
                await f.Reader.DisposeAsync();
                result.TrySetResult(null);
            }
            catch (Exception error)
            {
                result.TrySetResult(error);
            }
        });

        // Act
        await f.Reader.PushAsync(new ShellPageRequest("child")).WaitAsync(_timeout);
        AppShell.SetLifecycle(f.Host, life);

        // Assert
        (await result.Task.WaitAsync(_timeout)).Should().BeOfType<InvalidOperationException>();
        f.Reader.Root.Should().BeSameAs(f.Root);
        (await f.Reader.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LazyFactory_PushIntoOwnRoot_FailsFast(bool useBinding)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nested = new TaskCompletionSource<NavigationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var nav = f.Session.Navigation;
        var section = new ShellSection
        {
            Id = "lazy",
            RootPageRequest = new ShellPageRequest(async token =>
            {
                nested.TrySetResult(await nav.PushAsync(new ShellPageRequest("child"), token));
                return new ShellPageContent("root");
            })
        };
        f.Shell.Items.Add(section);

        // Act
        if (useBinding)
        {
            f.Shell.ActiveItem = section;
        }
        else
        {
            await nav.SelectSectionAsync(new ShellSectionId("lazy")).WaitAsync(_timeout);
        }

        // Assert
        (await nested.Task.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        (await nav.SelectSectionAsync(new ShellSectionId("lazy")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
        section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Lifecycle_CannotWaitOnOwnerDisposal_OtherSessionCanClose()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        await using var other = new AppShellSession();
        var outcome = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var life = new ShellLifecycle();
        life.Once(async _ =>
        {
            await other.DisposeAsync();
            try
            {
                await f.Session.DisposeAsync().AsTask().WaitAsync(_timeout);
                outcome.TrySetResult(null);
            }
            catch (Exception error)
            {
                outcome.TrySetResult(error);
            }
        });

        // Act
        AppShell.SetLifecycle(f.Section, life);

        // Assert
        (await outcome.Task.WaitAsync(_timeout + _timeout)).Should().BeOfType<InvalidOperationException>();
        (await f.Session.Navigation.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
    }
}
