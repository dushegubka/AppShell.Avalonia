namespace AppShell.Avalonia.Tests.Navigation.Session;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class NavigationQueueTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task BackgroundBack_WhileUiIsBusy_YieldsBetweenBatchesOfRejections()
    {
        // Arrange
        const int Count = 128;
        await using var f = new PageScopeNavigationFixture(maxPending: 0);
        var nav = f.Session.Navigation;
        var rejected = new List<NavigationResult>();
        var marker = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var delivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listener = nav.NavigationEvents.Subscribe<NavigationRejected>(item =>
        {
            Dispatcher.UIThread.VerifyAccess();
            rejected.Add(item.Result);
            if (rejected.Count == Count)
            {
                delivered.TrySetResult();
            }
        });

        // Act
        var calls = new Task<NavigationResult>[Count];
        var worker = new Thread(() =>
        {
            for (var index = 0; index < Count; index++)
            {
                calls[index] = nav.GoBackAsync();
            }

            Dispatcher.UIThread.Post(() => marker.SetResult(rejected.Count));
        });

        // Hold the dispatcher only until the producer has submitted the synchronous burst.
        worker.Start();
        worker.Join(_timeout).Should().BeTrue();
        calls.Should().OnlyContain(call => call.IsCompletedSuccessfully);

        // Assert
        (await marker.Task.WaitAsync(_timeout)).Should().BeLessThan(Count);
        await delivered.Task.WaitAsync(_timeout);
        rejected.Should().Equal(Enumerable.Repeat(NavigationResult.QueueFull, Count));
        (await Task.WhenAll(calls)).Should().Equal(rejected);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BackgroundBack_NoWaitingSlots_RejectsBeforeUiDispatch(bool withRegion)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture(maxPending: 0);
        var nav = f.Session.Navigation;
        await nav.PushAsync(new ShellPageRequest("detail")).WaitAsync(_timeout);
        if (withRegion)
        {
            var host = new NavigationPage();
            AppShell.SetRegion(host, new NavigationRegion());
            ((ContentPage)f.Section.CurrentPage!).Content = new Grid { Children = { host } };
            f.Window.UpdateLayout();
        }

        // Act
        var result = await Task.Run(() => nav.GoBackAsync(), TestContext.Current.CancellationToken).WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.QueueFull);
        f.Section.StackDepth.Should().Be(2);
        (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        f.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task BackgroundBack_OneSlot_ReleasesReservationBeforeTransition()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture(maxPending: 1);
        var nav = f.Session.Navigation;
        var active = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var opened = nav.PushAsync(new ShellPageRequest(token =>
            new ValueTask<ShellPageContent>(active.Task.WaitAsync(token))));
        using var cancel = new CancellationTokenSource();

        // Act
        var pending = nav.PushAsync(new ShellPageRequest("pending"), cancel.Token);
        var refused = await Task.Run(() => nav.GoBackAsync(), TestContext.Current.CancellationToken)
            .WaitAsync(_timeout);
        await cancel.CancelAsync();
        Func<Task> wait = () => pending.WaitAsync(_timeout);
        await wait.Should().ThrowAsync<OperationCanceledException>();
        active.SetResult(new ShellPageContent("ready"));
        await opened.WaitAsync(_timeout);

        // Assert
        refused.Should().Be(NavigationResult.QueueFull);
        (await Task.Run(() => nav.GoBackAsync(), TestContext.Current.CancellationToken).WaitAsync(_timeout)).Should()
            .Be(NavigationResult.Completed);
        (await Task.Run(() => nav.GoBackAsync(), TestContext.Current.CancellationToken).WaitAsync(_timeout)).Should()
            .Be(NavigationResult.NoHistory);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(64)]
    public async Task BusyStack_RejectsOnlyExcessRequests_WithoutStartingTheirFactories(int limit)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture(maxPending: limit);
        var nav = f.Session.Navigation;
        var rejected = new List<NavigationResult>();
        using var listener = nav.NavigationEvents.Subscribe<NavigationRejected>(item => rejected.Add(item.Result));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = nav.PushAsync(new ShellPageRequest(async token =>
        {
            started.TrySetResult();
            return await release.Task.WaitAsync(token);
        }));
        await started.Task.WaitAsync(_timeout);
        var pending = Enumerable.Range(0, limit)
            .Select(i => nav.ReplaceAsync(new ShellPageRequest(i))).ToArray();
        var created = false;
        try
        {
            // Act
            var overflow = await nav.PushAsync(new ShellPageRequest(_ =>
            {
                created = true;
                return ValueTask.FromResult(new ShellPageContent("excess"));
            })).WaitAsync(_timeout);

            // Assert
            overflow.Should().Be(NavigationResult.QueueFull);
            created.Should().BeFalse();
            rejected.Should().ContainSingle().Which.Should().Be(NavigationResult.QueueFull);
            pending.Any(task => task.IsCompleted).Should().BeFalse();
        }
        finally
        {
            release.TrySetResult(new ShellPageContent("opened"));
        }

        (await active.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        var results = await Task.WhenAll(pending).WaitAsync(_timeout);
        results.Should().Equal(Enumerable.Repeat(NavigationResult.Completed, limit));
        (await nav.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task FailedFactoryAfterMassCancellation_ReleasesCapacityAndPreservesStack()
    {
        // Arrange
        const int Capacity = 32;
        await using var f = new PageScopeNavigationFixture(maxPending: Capacity);
        var nav = f.Session.Navigation;
        var root = f.Section.CurrentPage;
        var release = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = nav.PushAsync(new ShellPageRequest(token =>
            new ValueTask<ShellPageContent>(release.Task.WaitAsync(token))));
        using var cancel = new CancellationTokenSource();
        var calls = 0;
        var waiting = Enumerable.Range(0, Capacity).Select(_ => nav.PushAsync(new ShellPageRequest(_ =>
        {
            calls++;
            return ValueTask.FromResult(new ShellPageContent(new object()));
        }), cancel.Token)).ToArray();

        // Act
        cancel.Cancel();
        var all = Task.WhenAll(waiting);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => all.WaitAsync(_timeout));
        var failure = new InvalidOperationException();
        release.SetException(failure);
        var observed = await Assert.ThrowsAsync<InvalidOperationException>(() => active.WaitAsync(_timeout));

        // Assert
        observed.Should().BeSameAs(failure);
        waiting.Should().OnlyContain(task => task.IsCanceled);
        calls.Should().Be(0);
        f.Section.CurrentPage.Should().BeSameAs(root);
        var resume = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var next = nav.PushAsync(new ShellPageRequest(token =>
            new ValueTask<ShellPageContent>(resume.Task.WaitAsync(token))));
        var refill = Enumerable.Range(0, Capacity).Select(i => nav.ReplaceAsync(new ShellPageRequest(i))).ToArray();
        try
        {
            refill.Should().OnlyContain(task => !task.IsCompleted);
            (await nav.PushAsync(new ShellPageRequest("overflow")).WaitAsync(_timeout))
                .Should().Be(NavigationResult.QueueFull);
        }
        finally
        {
            resume.TrySetResult(new ShellPageContent(new object()));
        }

        (await next.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        (await Task.WhenAll(refill).WaitAsync(_timeout)).Should()
            .Equal(Enumerable.Repeat(NavigationResult.Completed, Capacity));
        f.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task CancelPending_ReleasesSlotAndPreservesCurrentOperation()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture(maxPending: 1);
        var nav = f.Session.Navigation;
        var release = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = nav.PushAsync(new ShellPageRequest(token =>
            new ValueTask<ShellPageContent>(release.Task.WaitAsync(token))));
        using var cancel = new CancellationTokenSource();
        var pending = nav.PushAsync(new ShellPageRequest("canceled"), cancel.Token);
        Task<NavigationResult> replacement;
        try
        {
            // Act
            cancel.Cancel();
            Func<Task> wait = () => pending.WaitAsync(_timeout);
            await wait.Should().ThrowAsync<OperationCanceledException>();
            replacement = nav.PushAsync(new ShellPageRequest("replacement"));

            // Assert
            replacement.IsCompleted.Should().BeFalse();
            first.IsCompleted.Should().BeFalse();
        }
        finally
        {
            release.TrySetResult(new ShellPageContent("first"));
        }

        (await replacement.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        (await first.WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        f.Section.StackDepth.Should().Be(3);
    }

    [AvaloniaFact]
    public async Task UnattachedRegion_ReportsQueueFullForOrdinaryTypedAndResultRequests()
    {
        // Arrange
        await using var region = new NavigationRegion { MaxPendingNavigations = 1 };
        using var cancel = new CancellationTokenSource();
        var waiting = region.PushAsync(new ShellPageRequest("pending"), cancel.Token);

        // Act
        var standard = await region.PushAsync(new ShellPageRequest("overflow")).WaitAsync(_timeout);
        var typed = await region.PushAsync(AppShellPages.RegionMessage, 4).WaitAsync(_timeout);
        var result = await region.PushForResultAsync<int, int>(3, _ => new ShellPageContent("unused"))
            .WaitAsync(_timeout);

        // Assert
        standard.Should().Be(NavigationResult.QueueFull);
        typed.Should().Be(NavigationResult.QueueFull);
        result.Should().BeOfType<ShellPageResult<int>.NotOpened>().Which.Reason.Should().Be(NavigationResult.QueueFull);
        waiting.IsCompleted.Should().BeFalse();
        cancel.Cancel();
        Func<Task> wait = () => waiting.WaitAsync(_timeout);
        await wait.Should().ThrowAsync<OperationCanceledException>();
    }

    [AvaloniaFact]
    public async Task Limit_IsPerStack_AndRejectsNegativeValues()
    {
        // Arrange
        await using var first = new NavigationRegion { MaxPendingNavigations = 0 };
        await using var other = new NavigationRegion();
        await using var window = new AppShellSession();

        // Act
        var rejected = await first.PushAsync(new ShellPageRequest("busy")).WaitAsync(_timeout);
        var waiting = other.PushAsync(new ShellPageRequest("pending"));
        await other.DisposeAsync();

        // Assert
        window.MaxPendingNavigations.Should().Be(64);
        other.MaxPendingNavigations.Should().Be(64);
        rejected.Should().Be(NavigationResult.QueueFull);
        (await waiting.WaitAsync(_timeout)).Should().Be(NavigationResult.HostUnavailable);
        Action invalid = () => _ = new AppShellSession { MaxPendingNavigations = -1 };
        invalid.Should().Throw<ArgumentOutOfRangeException>();
    }

    [AvaloniaFact]
    public async Task Overflow_RejectedSelectionDoesNotSplitJoinedRequests()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture(maxPending: 1);
        var nav = f.Session.Navigation;
        var ready = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active =
            nav.PushAsync(new ShellPageRequest(token => new ValueTask<ShellPageContent>(ready.Task.WaitAsync(token))));
        var request = new ShellPageRequest("detail") { Options = PageOptions.JoinDuplicates(5) };
        var first = nav.PushAsync(request);
        Task<NavigationResult> duplicate;
        try
        {
            // Act
            var result = await nav.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(_timeout);
            duplicate = nav.PushAsync(request);

            // Assert
            result.Should().Be(NavigationResult.QueueFull);
            duplicate.IsCompleted.Should().BeFalse();
        }
        finally
        {
            ready.TrySetResult(new ShellPageContent("root"));
        }

        var results = await Task.WhenAll(active, first, duplicate).WaitAsync(_timeout);
        results.Should().OnlyContain(item => item == NavigationResult.Completed);
        f.Section.StackDepth.Should().Be(3);
    }

    [AvaloniaFact]
    public async Task RegionDeepLink_Overflow_IsAnExplicitRefusalInsteadOfAnUnknownTarget()
    {
        // Arrange
        await using var region = new NavigationRegion { MaxPendingNavigations = 0 };
        var links = new ShellDeepLinks().MapRegion("mail://inbox/{id}", region, AppShellPages.RegionMessage);

        // Act
        var result = await links.OpenDetailedAsync(new Uri("mail://inbox/1")).WaitAsync(_timeout);

        // Assert
        result.Navigation.Should().Be(NavigationResult.QueueFull);
        result.Status.Should().Be(DeepLinkStatus.Rejected);
    }
}
