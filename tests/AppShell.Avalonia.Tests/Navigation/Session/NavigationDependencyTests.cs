namespace AppShell.Avalonia.Tests.Navigation.Session;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class NavigationDependencyTests
{
    [AvaloniaFact]
    public async Task LazyRoot_FromIndependentSelection_CanResetAnUnrelatedStack()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture();
        using var limit = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = limit.Token;
        var done = new TaskCompletionSource<NavigationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        await a.Session.Navigation.PushAsync(new ShellPageRequest("detail"), token).WaitAsync(token);
        var inner = new ShellPageRequest(async ct =>
        {
            done.TrySetResult(await a.Session.Navigation.ResetSectionAsync(new("main"), ct).WaitAsync(ct));
            return new ShellPageContent("other window");
        });
        var lazy = new ShellSection
        {
            Id = "lazy",
            PageTransition = null,
            RootPageRequest = new ShellPageRequest(async ct =>
            {
                await b.Session.Navigation.PushAsync(inner, ct).WaitAsync(ct);
                return new ShellPageContent("root");
            })
        };
        a.Shell.Items.Add(lazy);

        // Act
        a.Shell.SelectedItem = lazy;
        var reset = await done.Task.WaitAsync(token);

        // Assert
        reset.Should().Be(NavigationResult.Completed);
        a.Section.StackDepth.Should().Be(1);
        a.Shell.SelectedSection.Should().BeSameAs(lazy);
    }

    [AvaloniaFact]
    public async Task LazyRoot_FromIndependentSelection_RefusesReturnToItsWaitingCaller()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture(maxPending: 0);
        await using var b = new PageScopeNavigationFixture();
        using var limit = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = limit.Token;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reverse = NavigationResult.Unspecified;
        var lazy = new ShellSection
        {
            Id = "lazy",
            PageTransition = null,
            RootPageRequest = new ShellPageRequest(async ct =>
            {
                entered.SetResult();
                await resume.Task.WaitAsync(ct);
                reverse = await a.Session.Navigation.PushAsync(new ShellPageRequest("cycle"), ct).WaitAsync(token);
                return new ShellPageContent("root");
            })
        };
        b.Shell.Items.Add(lazy);
        b.Shell.SelectedItem = lazy;
        await entered.Task.WaitAsync(token);

        // Act
        var opened = await a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            var detail = b.Session.Navigation.PushAsync(new ShellPageRequest("detail"), ct);
            resume.SetResult();
            return new ShellPageContent(await detail.WaitAsync(ct));
        }), token).WaitAsync(token);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        reverse.Should().Be(NavigationResult.Rejected);
        lazy.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task NestedRequest_CanUseAnIndependentRegionOfTheCallingWindow()
    {
        // Arrange
        await using var a = new RegionFixture();
        await using var b = new PageScopeNavigationFixture();
        using var limit = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = limit.Token;
        var regional = NavigationResult.Unspecified;
        var inner = new ShellPageRequest(async ct =>
        {
            regional = await a.Reader.PushAsync(new ShellPageRequest("local"), ct).WaitAsync(ct);
            return new ShellPageContent("inner");
        });

        // Act
        var result = await a.Root.PushAsync(new ShellPageRequest(async ct =>
        {
            var middle = await b.Session.Navigation.PushAsync(inner, ct).WaitAsync(ct);
            return new ShellPageContent(middle);
        }), token).WaitAsync(token);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        regional.Should().Be(NavigationResult.Completed);
        a.Host.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task CancelledRequest_Cycle_DoesNotReportRejection()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture();
        using var limit = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = limit.Token;
        var cancelled = false;
        var inner = new ShellPageRequest(async ct =>
        {
            try
            {
                await a.Session.Navigation.PushAsync(new ShellPageRequest("cancelled"), new CancellationToken(true))
                    .WaitAsync(ct);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                cancelled = true;
            }

            return new ShellPageContent("inner");
        });

        // Act
        await a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            await b.Session.Navigation.PushAsync(inner, ct).WaitAsync(ct);
            return new ShellPageContent("outer");
        }), token).WaitAsync(token);

        // Assert
        cancelled.Should().BeTrue();
        a.Section.StackDepth.Should().Be(2);
    }
}
