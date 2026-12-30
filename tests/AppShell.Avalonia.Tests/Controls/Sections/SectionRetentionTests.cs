namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class SectionRetentionTests
{
    [AvaloniaFact]
    public async Task LeaveAgainBeforeResetCompletes_DoesNotRecreateAnInactiveRoot()
    {
        var creations = 0;
        var main = SectionActivationFixture.EagerSection();
        var section = new ShellSection
        {
            Id = "lazy",
            Retention = SectionRetention.ReleaseOnLeave,
            RootPageRequest = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(++creations)))
        };
        await using var fixture = new SectionActivationFixture(main, section);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy"));
        var gate = new PageScopeNavigationPausedTransition();
        var push = section.PushAsync(new ContentPage(), gate);
        await gate.Started.WaitAsync(SectionActivationFixture.Timeout);
        try
        {
            fixture.Shell.SelectedItem = main;
            fixture.Shell.SelectedItem = section;
            fixture.Shell.SelectedItem = main;
        }
        finally
        {
            gate.Finish();
        }

        await push.WaitAsync(SectionActivationFixture.Timeout);
        await Dispatcher.UIThread.InvokeAsync(fixture.Window.UpdateLayout, DispatcherPriority.Background);
        Assert.Same(main, fixture.Shell.SelectedSection);
        Assert.Equal(1, creations);
        Assert.Empty(section.NavigationStack);
    }

    [AvaloniaFact]
    public async Task LeaveAndBack_ReleasesStackAndCreatesFreshRoot()
    {
        var main = SectionActivationFixture.EagerSection();
        await using var services = new ServiceCollection()
            .AddScoped(_ => new SectionActivationTrackingLifetime()).BuildServiceProvider();
        var lifetimes = new List<SectionActivationTrackingLifetime>();
        var section = new ShellSection
        {
            Id = "lazy",
            Retention = SectionRetention.ReleaseOnLeave,
            RootPageRequest = new ShellPageRequest(_ =>
            {
                var scope = services.CreateAsyncScope();
                lifetimes.Add(scope.ServiceProvider.GetRequiredService<SectionActivationTrackingLifetime>());
                return ValueTask.FromResult(new ShellPageContent("root", Lifetime: scope));
            })
        };
        main.BackTarget = section;
        await using var fixture = new SectionActivationFixture(main, section);
        var navigation = fixture.Session.Navigation;
        (await navigation.SelectSectionAsync(new ShellSectionId("lazy"))).Should().Be(NavigationResult.Completed);
        var page = section.CurrentPage;
        var lifetime = lifetimes.Single();
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await navigation.SelectSectionAsync(new ShellSectionId("main"), canceled.Token));
        section.CurrentPage.Should().BeSameAs(page);
        lifetime.Released.Should().BeFalse();

        var detail = new SectionActivationTrackingLifetime();
        (await navigation.PushAsync(new ShellPageRequest(new ShellPageContent("detail", Lifetime: detail))))
            .Should().Be(NavigationResult.Completed);
        (await navigation.SelectSectionAsync(new ShellSectionId("main"))).Should().Be(NavigationResult.Completed);
        section.NavigationStack.Should().BeEmpty();
        section.Content.Should().BeNull();
        await detail.ReleasedTask.WaitAsync(SectionActivationFixture.Timeout);
        await lifetime.ReleasedTask.WaitAsync(SectionActivationFixture.Timeout);

        (await navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        lifetimes.Should().HaveCount(2);
        lifetimes.Last().Released.Should().BeFalse();
        section.CurrentPage.Should().NotBeNull().And.NotBeSameAs(page);
        navigation.Current.CurrentContent.Should().Be("root");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LeavingRenderedSection_ReleasesViewWhileSectionIsAlive(bool showBar)
    {
        var views = new List<WeakReference>();
        var section = new ShellSection
        {
            Id = "lazy",
            Retention = SectionRetention.ReleaseOnLeave,
            RootPageRequest = new ShellPageRequest(_ =>
            {
                var view = new Border();
                var page = new ContentPage { Content = view };
                NavigationPage.SetHasNavigationBar(page, showBar);
                views.Add(new WeakReference(view));
                return ValueTask.FromResult(new ShellPageContent(page));
            })
        };
        var main = SectionActivationFixture.EagerSection();
        await using var fixture = new SectionActivationFixture(main, section);
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy")))
            .Should().Be(NavigationResult.Completed);
        Draw();
        fixture.Shell.SelectedItem = main;
        Draw();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(views.Single().IsAlive);
        GC.KeepAlive(section);

        void Draw()
        {
            fixture.Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public async Task RapidReselection_CancelsOldFactoryAndDiscardsItsLateResult()
    {
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = new SectionActivationTrackingLifetime();
        var section = new ShellSection
        {
            Id = "lazy",
            Retention = SectionRetention.ReleaseOnLeave,
            RootPageRequest = new ShellPageRequest(token => started.TrySetResult(token)
                ? new ValueTask<ShellPageContent>(finished.Task)
                : ValueTask.FromResult(new ShellPageContent("second")))
        };
        var main = SectionActivationFixture.EagerSection();
        await using var fixture = new SectionActivationFixture(main, section);
        fixture.Shell.SelectedItem = section;
        var first = await started.Task.WaitAsync(SectionActivationFixture.Timeout);
        try
        {
            fixture.Shell.SelectedItem = main;
            first.IsCancellationRequested.Should().BeTrue();
            (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("lazy")))
                .Should().Be(NavigationResult.Completed);
        }
        finally
        {
            finished.TrySetResult(new ShellPageContent("first", Lifetime: late));
        }

        await late.ReleasedTask.WaitAsync(SectionActivationFixture.Timeout);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("second");
    }
}
