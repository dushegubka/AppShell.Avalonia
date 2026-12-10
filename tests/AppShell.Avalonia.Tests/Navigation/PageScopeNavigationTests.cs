namespace AppShell.Avalonia.Tests.Navigation;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class PageScopeNavigationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task PageScope_ClosesQueuedAndVisibleOverlaysWhenPageIsRemoved()
    {
        // Arrange
        await using var fixture = new Fixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("editor"));
        var owner = (await fixture.Session.StackNavigation.GetCurrentPageAsync())!;
        var sessionDialog = fixture.Session.Dialogs.ShowAsync<string, bool>("session dialog", static context => context.Input);
        var pageDialog = owner.Dialogs.ShowAsync<string, bool>("page dialog", static context => context.Input);
        var pageToast = owner.Toasts.ShowAsync<string, bool>("page toast", static context => context.Input);
        Dispatcher.UIThread.RunJobs();
        fixture.Host.Dialog!.Content.Should().Be("session dialog");
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("page toast");

        // Act
        var root = fixture.RootScope;
        var result = await fixture.Session.StackNavigation.PopToAsync(root);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        (await pageDialog.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
        (await pageToast.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
        sessionDialog.IsCompleted.Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().Be("session dialog");
        fixture.Host.Toasts.Should().BeEmpty();

        var late = await owner.Dialogs.ShowAsync<int, bool>(1,
            static _ => throw new InvalidOperationException()).WaitAsync(_timeout);
        late.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
    }

    [AvaloniaFact]
    public async Task PageScope_RemainsOpenWhenItsSectionIsHidden()
    {
        // Arrange
        await using var fixture = new Fixture();
        var owner = fixture.RootScope;
        var toast = owner.Toasts.ShowAsync<string, bool>("page toast", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        var result = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Assert
        result.Should().Be(NavigationResult.Completed);
        toast.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("page toast");
    }

    [AvaloniaFact]
    public async Task PopTo_MatchesPageInstanceAndReleasesRemovedPages()
    {
        // Arrange
        await using var fixture = new Fixture();
        const string SharedContent = "same content";
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(SharedContent));
        var target = (await fixture.Session.StackNavigation.GetCurrentPageAsync())!;
        var targetPage = fixture.Section.CurrentPage;
        var released = new TrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(SharedContent, Lifetime: released))));
        var duplicate = (await fixture.Session.StackNavigation.GetCurrentPageAsync())!;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("last page"));

        // Act
        var result = await fixture.Session.StackNavigation.PopToAsync(target);
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(targetPage);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        released.Released.Should().BeTrue();
        (await fixture.Session.StackNavigation.PopToAsync(duplicate)).Should().Be(NavigationResult.UnknownPage);
    }

    [AvaloniaFact]
    public async Task PopTo_RejectsNavigationWhenTheActivePageVetoesIt()
    {
        // Arrange
        await using var fixture = new Fixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded page", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var active = fixture.Section.CurrentPage;

        // Act
        var result = await fixture.Session.StackNavigation.PopToAsync(fixture.RootScope);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(active);
    }

    [AvaloniaFact]
    public async Task PopTo_CancellationDuringFactoryGuardLeavesTheStackIntact()
    {
        // Arrange
        await using var fixture = new Fixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var permit = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded editor", CanLeaveAsync: _ =>
            {
                entered.TrySetResult();
                return new ValueTask<bool>(permit.Task);
            }))));
        using var cancellation = new CancellationTokenSource();
        var active = fixture.Section.CurrentPage;

        // Act
        var popping = fixture.Session.StackNavigation.PopToAsync(fixture.RootScope, cancellation.Token);
        try
        {
            await entered.Task.WaitAsync(_timeout);
            cancellation.Cancel();
        }
        finally
        {
            permit.TrySetResult(true);
        }

        // Assert
        Func<Task> complete = async () => await popping.WaitAsync(_timeout);
        await complete.Should().ThrowAsync<OperationCanceledException>();
        fixture.Section.CurrentPage.Should().BeSameAs(active);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Replace_UsesFactoryAndReleasesOldPageWithoutAddingHistory()
    {
        // Arrange
        await using var fixture = new Fixture();
        var oldLifetime = new TrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("payment", Lifetime: oldLifetime))));

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceAsync(new ShellPageRequest("receipt"));
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        oldLifetime.Released.Should().BeTrue();
        fixture.Section.NavigationStack.Cast<ContentPage>().Select(page => page.Content)
            .Should().Equal("root", "receipt");
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("root");
    }

    [AvaloniaFact]
    public async Task Replace_RejectsPageThatBelongsToAnotherSectionWithoutChangingEitherStack()
    {
        // Arrange
        await using var fixture = new Fixture();
        var active = fixture.Section.CurrentPage;
        var foreign = fixture.OtherSection.CurrentPage!;

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceAsync(new ShellPageRequest(foreign));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(active);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(foreign);
    }

    [AvaloniaFact]
    public async Task Replace_RejectsPageClaimedByAnotherSectionWhileGuardWaits()
    {
        // Arrange
        await using var fixture = new Fixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var permit = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded editor", CanLeaveAsync: _ =>
            {
                entered.TrySetResult();
                return new ValueTask<bool>(permit.Task);
            }))));
        var active = fixture.Section.CurrentPage;
        var replacement = new ContentPage { Content = "replacement" };

        // Act
        var replacing = fixture.Session.StackNavigation.ReplaceAsync(new ShellPageRequest(replacement));
        try
        {
            await entered.Task.WaitAsync(_timeout);
            await fixture.OtherSection.PushAsync(replacement, null);
        }
        finally
        {
            permit.TrySetResult(true);
        }

        // Assert
        (await replacing.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(active);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(replacement);
    }

    [AvaloniaFact]
    public async Task Replace_WhenVetoedReleasesUnusedFactoryResources()
    {
        // Arrange
        await using var fixture = new Fixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded page", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var newLifetime = new TrackingLifetime();
        var request = new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("replacement", Lifetime: newLifetime)));

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceAsync(request);
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("guarded page");
        newLifetime.Released.Should().BeTrue();
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly Window _window;
        private readonly ShellPageScope? _root;

        public Fixture()
        {
            Section = new ShellSection
            {
                Id = "main",
                Content = new ContentPage { Content = "root" },
                PageTransition = null
            };
            var shell = new AppShell { Session = Session };
            OtherSection = new ShellSection { Id = "other", Content = new ContentPage { Content = "other" } };
            shell.Items.Add(Section);
            shell.Items.Add(OtherSection);
            shell.SelectedIndex = 0;
            Host = new AppShellOverlayHost { Session = Session, Content = shell };
            _window = new Window { Width = 480, Height = 400, Content = Host };
            _window.Styles.Add(new FluentTheme());
            var overlayTheme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
            _window.Resources.MergedDictionaries.Add(new ResourceInclude(overlayTheme) { Source = overlayTheme });
            Host.Theme = _window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
            shell.Theme = _window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            _window.Show();
            var root = Session.StackNavigation.GetCurrentPageAsync();
            Dispatcher.UIThread.RunJobs();
            _root = root.GetAwaiter().GetResult();
        }

        public AppShellSession Session { get; } = new();
        public AppShellOverlayHost Host { get; }
        public ShellSection Section { get; }
        public ShellSection OtherSection { get; }
        public ShellPageScope RootScope => _root!;

        public async ValueTask DisposeAsync()
        {
            _window.Close();
            await Session.DisposeAsync();
        }
    }

    private sealed class TrackingLifetime : IAsyncDisposable
    {
        public bool Released { get; private set; }

        public ValueTask DisposeAsync()
        {
            Released = true;
            return ValueTask.CompletedTask;
        }
    }
}
