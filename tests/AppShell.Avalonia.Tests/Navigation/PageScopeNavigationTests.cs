namespace AppShell.Avalonia.Tests.Navigation;

using System.Windows.Input;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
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
    public async Task Push_ReusesKeyedPageBeforeCallingTheFactory()
    {
        await using var fixture = new Fixture();
        var key = new ShellPageKey(42);
        var page = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });

        var reopened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(
            _ => throw new InvalidOperationException())
        {
            Options = new ShellPageOptions { Key = key, Reuse = ShellPageReuse.ReuseCurrent }
        });

        reopened.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Push_PopToExistingRetainsTheKeyedPageAndReleasesPagesAboveIt()
    {
        await using var fixture = new Fixture();
        var key = new ShellPageKey(42);
        var page = new ContentPage();
        var above = new TrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("above", Lifetime: above))));

        var reopened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(
            _ => throw new InvalidOperationException())
        {
            Options = new ShellPageOptions { Key = key, Reuse = ShellPageReuse.PopToExisting }
        });
        await fixture.Session.WhenPagesReleasedAsync();

        reopened.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        above.Released.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Push_StillReusesALiveKeyedPageAfterItsSectionIsReadded()
    {
        await using var fixture = new Fixture();
        var key = new ShellPageKey(42);
        var page = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = key }
        });

        fixture.Shell.Items.Remove(fixture.Section);
        fixture.Shell.Items.Add(fixture.Section);

        var opened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(
            _ => throw new InvalidOperationException())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("main"), Key = key, Reuse = ShellPageReuse.ReuseCurrent
            }
        });

        opened.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().HaveCount(2);

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Section.PushAsync(page);
        var replacement = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(replacement)
        {
            Options = new ShellPageOptions { Key = key, Reuse = ShellPageReuse.ReuseCurrent }
        });
        fixture.Section.CurrentPage.Should().BeSameAs(replacement);

        fixture.Shell.Items.Remove(fixture.Section);
        (await fixture.Section.PopAsync()).Should().BeSameAs(replacement);
        await fixture.Section.PushAsync(replacement);
        fixture.Shell.Items.Add(fixture.Section);

        var final = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(final)
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("main"), Key = key, Reuse = ShellPageReuse.ReuseCurrent
            }
        });
        fixture.Section.CurrentPage.Should().BeSameAs(final);
    }

    [AvaloniaFact]
    public async Task Push_DeclinedSectionChangeDoesNotCreateThePage()
    {
        await using var fixture = new Fixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        var opened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(
            _ => throw new InvalidOperationException())
        {
            Options = new ShellPageOptions { Section = new ShellSectionId("other") }
        });

        opened.Should().Be(NavigationResult.Rejected);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
        fixture.OtherSection.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task Back_WhenReturnIsEnabled_PopsDetailsThenReturnsToTheOriginalStack()
    {
        await using var fixture = new Fixture();
        fixture.OtherSection.PageTransition = null;
        var source = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(source));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.OtherSection.NavigationStack.Should().ContainSingle();
        fixture.Session.Navigation.CanGoBack.Should().BeTrue();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);

        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
        fixture.Section.CurrentPage.Should().BeSameAs(source);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaFact]
    public async Task Back_WhenRootDeniesLeaving_ConsumesSystemBackAndPreservesTheReturn()
    {
        await using var fixture = new Fixture();
        fixture.OtherSection.PageTransition = null;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });
        await fixture.Session.Navigation.GoBackAsync();
        var root = fixture.OtherSection.CurrentPage!;
        var allow = false;
        var attempts = 0;
        AppShell.SetCanLeaveCommand(root, new SectionLeaveCommand(request =>
        {
            attempts++;
            if (allow)
            {
                request.Allow();
            }
            else
            {
                request.Deny();
            }
        }));

        var systemBack = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        fixture.Window.RaiseEvent(systemBack);
        systemBack.Handled.Should().BeTrue();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Rejected);

        attempts.Should().Be(2);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(root);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.Session.Navigation.CanGoBack.Should().BeTrue();

        allow = true;
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
    }

    [AvaloniaFact]
    public async Task Back_WhenLaterCrossSectionOpeningOptsOut_DiscardsTheOldReturn()
    {
        await using var fixture = new Fixture();
        fixture.OtherSection.PageTransition = null;
        var section = new ShellSectionId("other");
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions { Section = section, ReturnToPreviousSectionOnBack = true }
        });
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"))).Should()
            .Be(NavigationResult.Completed);

        (await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions { Section = section }
        })).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }

    [AvaloniaFact]
    public async Task Back_WhenPreviousSectionIsTemporarilyDisabled_DoesNotConsumeSystemBack()
    {
        await using var fixture = new Fixture();
        fixture.OtherSection.PageTransition = null;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);

        TabbedPage.SetIsTabEnabled(fixture.Section, false);

        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        var systemBack = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        fixture.Window.RaiseEvent(systemBack);
        systemBack.Handled.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);

        TabbedPage.SetIsTabEnabled(fixture.Section, true);

        fixture.Session.Navigation.CanGoBack.Should().BeTrue();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
    }

    [AvaloniaFact]
    public async Task Back_WhenPreviousSectionWasRemoved_DoesNotLeaveTheCurrentRoot()
    {
        await using var fixture = new Fixture();
        fixture.OtherSection.PageTransition = null;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions
            {
                Section = new ShellSectionId("other"),
                ReturnToPreviousSectionOnBack = true
            }
        });
        await fixture.Session.Navigation.GoBackAsync();
        fixture.Shell.Items.Remove(fixture.Section);

        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }

    [AvaloniaFact]
    public async Task Push_SelectsTheSpecifiedSectionAndOpensInItsStack()
    {
        await using var fixture = new Fixture();
        fixture.OtherSection.PageTransition = null;
        var page = new ContentPage();

        var opened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Section = new ShellSectionId("other") }
        });

        opened.Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(page);
        fixture.Section.NavigationStack.Should().ContainSingle();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }

    [AvaloniaFact]
    public async Task PushAndBack_UseThePageSpecificNativeTransitions()
    {
        await using var fixture = new Fixture();
        var enter = new RecordingTransition();
        var exit = new RecordingTransition();

        var opened = await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new ContentPage())
        {
            Options = new ShellPageOptions { Transitions = new ShellPageTransitions(enter, exit) }
        });

        opened.Should().Be(NavigationResult.Completed);
        enter.Calls.Should().Be(1);
        exit.Calls.Should().Be(0);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        exit.Calls.Should().Be(1);
    }

    private sealed class RecordingTransition : IPageTransition
    {
        public int Calls { get; private set; }

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }

    [AvaloniaFact]
    public async Task RegisteredPage_OpensTheExactInstanceFromTheWindowProviderOnTheUiThread()
    {
        // Arrange
        var model = new object();
        var page = new RegisteredPage(model);
        var services = new PageProvider(page);
        await using var fixture = new Fixture(services);

        // Act
        var result = await Task.Run(() => fixture.Session.PushAsync<RegisteredPage>()).WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        page.DataContext.Should().BeSameAs(model);
        services.RequestedTypes.Should().Equal(typeof(RegisteredPage));
        services.ResolvedOnUiThread.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task RegisteredPage_WithoutAnAttachedHostDoesNotResolveServices()
    {
        // Arrange
        var services = new PageProvider(new RegisteredPage(new object()));
        await using var session = new AppShellSession { PageServices = services };

        // Act
        var result = await session.PushAsync<RegisteredPage>();

        // Assert
        result.Should().Be(NavigationResult.HostUnavailable);
        services.RequestedTypes.Should().BeEmpty();
    }

    [AvaloniaTheory]
    [InlineData(false, "*PageServices*")]
    [InlineData(true, "*RegisteredPage*")]
    public async Task RegisteredPage_MissingConfigurationFailsWithoutChangingTheStack(bool hasProvider, string message)
    {
        // Arrange
        await using var fixture = new Fixture(hasProvider ? new PageProvider(null) : null);

        // Act
        Func<Task> open = () => fixture.Session.PushAsync<RegisteredPage>();

        // Assert
        await open.Should().ThrowAsync<InvalidOperationException>().WithMessage(message);
        fixture.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task RegisteredPage_CachedInstanceDoesNotDuplicateAnExistingEntry()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var services = new PageProvider(page);
        await using var fixture = new Fixture(services);
        await fixture.Session.PushAsync<RegisteredPage>();

        // Act
        var repeated = await fixture.Session.PushAsync<RegisteredPage>();

        // Assert
        repeated.Should().Be(NavigationResult.Completed);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        fixture.Section.CurrentPage.Should().BeSameAs(page);

        // Act
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("details"));
        var buried = await fixture.Session.PushAsync<RegisteredPage>();

        // Assert
        buried.Should().Be(NavigationResult.Rejected);
        fixture.Section.NavigationStack.Should().HaveCount(3);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("details");
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsReleasedOnlyAfterBackClosesItsPage()
    {
        // Arrange
        var firstPage = new RegisteredPage(new object());
        var secondPage = new RegisteredPage(new object());
        var firstScope = new TrackingServiceScope(new PageProvider(firstPage));
        var secondScope = new TrackingServiceScope(new PageProvider(secondPage));
        await using var fixture = new Fixture(pageScopeFactory: new ScopeFactory(firstScope, secondScope));

        // Act
        (await fixture.Session.PushAsync<RegisteredPage>()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.PushAsync<RegisteredPage>()).Should().Be(NavigationResult.Completed);

        // Assert
        fixture.Section.CurrentPage.Should().BeSameAs(secondPage);
        firstScope.DisposeCount.Should().Be(0);
        secondScope.DisposeCount.Should().Be(0);

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Session.WhenPagesReleasedAsync();

        fixture.Section.CurrentPage.Should().BeSameAs(firstPage);
        firstScope.DisposeCount.Should().Be(0);
        secondScope.DisposeCount.Should().Be(1);

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Session.WhenPagesReleasedAsync();

        firstScope.DisposeCount.Should().Be(1);
        secondScope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsReleasedWhenTheCurrentPageRejectsPush()
    {
        // Arrange
        var scope = new TrackingServiceScope(new PageProvider(new RegisteredPage(new object())));
        await using var fixture = new Fixture(pageScopeFactory: new ScopeFactory(scope));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded page", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var current = fixture.Section.CurrentPage;

        // Act
        var result = await fixture.Session.PushAsync<RegisteredPage>();
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(current);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsReleasedWhenResolutionFails()
    {
        // Arrange
        var scope = new TrackingServiceScope(new PageProvider(null));
        await using var fixture = new Fixture(pageScopeFactory: new ScopeFactory(scope));

        // Act
        Func<Task> open = () => fixture.Session.PushAsync<RegisteredPage>();

        // Assert
        await open.Should().ThrowAsync<InvalidOperationException>().WithMessage("*RegisteredPage*");
        await fixture.Session.WhenPagesReleasedAsync();

        fixture.Section.NavigationStack.Should().ContainSingle();
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_DoesNotLeaveADisposedPageInAReaddedSection()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new Fixture(pageScopeFactory: new ScopeFactory(scope));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("unscoped page"));
        await fixture.Session.PushAsync<RegisteredPage>();
        var disposeCountDuringNavigation = -1;
        page.NavigatedFrom += (_, _) => disposeCountDuringNavigation = scope.DisposeCount;

        // Act
        fixture.Shell.Items.Remove(fixture.Section);
        await fixture.Session.WhenPagesReleasedAsync();
        fixture.Shell.Items.Add(fixture.Section);
        var selected = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        selected.Should().Be(NavigationResult.Completed);
        disposeCountDuringNavigation.Should().Be(0);
        scope.DisposeCount.Should().Be(1);
        fixture.Section.NavigationStack.Should().HaveCount(2).And.NotContain(page);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("unscoped page");
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_WaitsForTheNativeTransitionBeforeRemovingItsPage()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new Fixture(pageScopeFactory: new ScopeFactory(scope));
        var transition = new PausedTransition();
        fixture.Section.PageTransition = transition;
        var opening = fixture.Session.PushAsync<RegisteredPage>();

        // Act
        try
        {
            await transition.Started.WaitAsync(_timeout);
            fixture.Shell.Items.Remove(fixture.Section);
            scope.DisposeCount.Should().Be(0);
        }
        finally
        {
            transition.Finish();
        }

        // Assert
        (await opening.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        await fixture.Session.WhenPagesReleasedAsync();

        fixture.Section.NavigationStack.Should().ContainSingle();
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsNotCreatedWhenNoHostIsAttached()
    {
        // Arrange
        var factory = new ScopeFactory();
        await using var session = new AppShellSession { PageScopeFactory = factory };

        // Act
        var result = await session.PushAsync<RegisteredPage>();

        // Assert
        result.Should().Be(NavigationResult.HostUnavailable);
        factory.CreatedCount.Should().Be(0);
    }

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

    private sealed class SectionLeaveCommand : ICommand
    {
        private readonly Action<PageLeaveRequest> _run;

        public SectionLeaveCommand(Action<PageLeaveRequest> run)
        {
            _run = run;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

        public void Execute(object? parameter) => _run((PageLeaveRequest)parameter!);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly Window _window;
        private readonly ShellPageScope? _root;

        public Fixture(IServiceProvider? pageServices = null, IServiceScopeFactory? pageScopeFactory = null)
        {
            Session = new AppShellSession { PageServices = pageServices, PageScopeFactory = pageScopeFactory };
            Section = new ShellSection
            {
                Id = "main",
                Content = new ContentPage { Content = "root" },
                PageTransition = null
            };
            Shell = new AppShell { Session = Session };
            OtherSection = new ShellSection { Id = "other", Content = new ContentPage { Content = "other" } };
            Shell.Items.Add(Section);
            Shell.Items.Add(OtherSection);
            Shell.SelectedIndex = 0;
            Host = new AppShellOverlayHost { Session = Session, Content = Shell };
            _window = new Window { Width = 480, Height = 400, Content = Host };
            _window.Styles.Add(new FluentTheme());
            var overlayTheme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
            _window.Resources.MergedDictionaries.Add(new ResourceInclude(overlayTheme) { Source = overlayTheme });
            Host.Theme = _window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
            Shell.Theme = _window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            _window.Show();
            var root = Session.StackNavigation.GetCurrentPageAsync();
            Dispatcher.UIThread.RunJobs();
            _root = root.GetAwaiter().GetResult();
        }

        public AppShellSession Session { get; }
        public AppShellOverlayHost Host { get; }
        public AppShell Shell { get; }
        public Window Window => _window;
        public ShellSection Section { get; }
        public ShellSection OtherSection { get; }
        public ShellPageScope RootScope => _root!;

        public async ValueTask DisposeAsync()
        {
            _window.Close();
            await Session.DisposeAsync();
        }
    }

    private sealed class RegisteredPage : ContentPage
    {
        public RegisteredPage(object model)
        {
            DataContext = model;
        }
    }

    private sealed class PageProvider : IServiceProvider
    {
        private readonly RegisteredPage? _page;

        public PageProvider(RegisteredPage? page)
        {
            _page = page;
        }

        public List<Type> RequestedTypes { get; } = [];
        public bool ResolvedOnUiThread { get; private set; }

        public object? GetService(Type serviceType)
        {
            RequestedTypes.Add(serviceType);
            ResolvedOnUiThread = Dispatcher.UIThread.CheckAccess();
            return serviceType == typeof(RegisteredPage) ? _page : null;
        }
    }

    private sealed class PausedTransition : IPageTransition
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Started => _started.Task;

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            _started.TrySetResult();
            return _finished.Task;
        }

        public void Finish() => _finished.TrySetResult();
    }

    private sealed class ScopeFactory : IServiceScopeFactory
    {
        private readonly Queue<TrackingServiceScope> _scopes;

        public ScopeFactory(params TrackingServiceScope[] scopes)
        {
            _scopes = new Queue<TrackingServiceScope>(scopes);
        }

        public int CreatedCount { get; private set; }

        public IServiceScope CreateScope()
        {
            CreatedCount++;
            return _scopes.Dequeue();
        }
    }

    private sealed class TrackingServiceScope : IServiceScope, IAsyncDisposable
    {
        public TrackingServiceScope(IServiceProvider serviceProvider)
        {
            ServiceProvider = serviceProvider;
        }

        public IServiceProvider ServiceProvider { get; }
        public int DisposeCount { get; private set; }

        public void Dispose() => throw new NotSupportedException();

        public ValueTask DisposeAsync()
        {
            DisposeCount++;
            return ValueTask.CompletedTask;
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
