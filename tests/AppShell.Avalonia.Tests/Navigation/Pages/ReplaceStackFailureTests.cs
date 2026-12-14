namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Events;

public sealed class ReplaceStackFailureTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceStack_OldRootThrowsOnRemoval_KeepsBackAndNextReplacementUsable(bool observerThrows)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        var root = section.CurrentPage!;
        await section.PushAsync(new ContentPage());
        var failure = new FormatException();
        root.NavigatedFrom += (_, _) => throw failure;
        var target = new ContentPage();
        var navigation = fixture.Session.StackNavigation;
        var secondary = new InvalidOperationException();
        var reported = new List<Exception>();
        fixture.Session.PageCleanupFailed += (_, error) => reported.Add(error);
        navigation.Changed += (_, snapshot) =>
        {
            if (observerThrows && snapshot.Section is not null && !snapshot.CanGoBack &&
                ReferenceEquals(section.CurrentPage, target))
            {
                throw secondary;
            }
        };

        // Act
        Func<Task> open = () => navigation.ReplaceStackAsync(new ShellPageRequest(target))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        (await open.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(failure);
        if (observerThrows)
        {
            reported.Should().ContainSingle().Which.Should().BeSameAs(secondary);
        }

        section.StackDepth.Should().Be(1);
        section.CurrentPage.Should().BeSameAs(target);
        navigation.CanGoBack.Should().BeFalse();
        (await navigation.GoBackAsync().WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.NoHistory);
        var next = new ContentPage();
        (await navigation.ReplaceStackAsync(new ShellPageRequest(next)).WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.Completed);
        section.NavigationStack.Should().Equal(next);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_DetachedOnArrival_PreservesCancellationFromThePage()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Section.PushAsync(new ContentPage());
        var target = new ContentPage();
        var shell = fixture.Shell;
        var error = new OperationCanceledException();
        target.NavigatedTo += (_, _) =>
        {
            shell.Session = null;
            throw error;
        };

        // Act
        var navigation = fixture.Session.StackNavigation;
        Func<Task> open = () => navigation.ReplaceStackAsync(new ShellPageRequest(target))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        (await open.Should().ThrowAsync<OperationCanceledException>()).Which.Should().BeSameAs(error);
        fixture.Section.NavigationStack.Should().Equal(target);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceStack_RemovalObserverAlsoThrows_FinishesCleanupAndKeepsArrivalFailure(
        bool beforePageRemoved)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        var hidden = new ContentPage();
        var lifetime = new PageScopeNavigationTrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(hidden, Lifetime: lifetime))));
        await section.PushAsync(new ContentPage());
        var target = new ContentPage();
        var original = new FormatException();
        var secondary = new InvalidOperationException();
        target.NavigatedTo += (_, _) => throw original;
        if (beforePageRemoved)
        {
            hidden.NavigatedFrom += (_, _) => throw secondary;
        }
        else
        {
            section.PageRemoved += (_, args) =>
            {
                if (ReferenceEquals(args.Page, hidden))
                {
                    throw secondary;
                }
            };
        }

        var reported = new List<Exception>();
        fixture.Session.PageCleanupFailed += (_, error) =>
        {
            reported.Add(error);
            throw new NotSupportedException();
        };

        // Act
        var navigation = fixture.Session.StackNavigation;
        Func<Task> open = () => navigation.ReplaceStackAsync(new ShellPageRequest(target))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        (await open.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(original);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        lifetime.Released.Should().BeTrue();
        reported.Should().ContainSingle().Which.Should().BeSameAs(secondary);
        section.NavigationStack.Should().Equal(target);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_HiddenGuardThrows_PreservesOldHistoryAndOriginalException()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var root = fixture.Section.CurrentPage!;
        var top = new ContentPage();
        await fixture.Section.PushAsync(top);
        var error = new FormatException();
        AppShell.SetCanLeaveCommand(root, new SectionLeaveCommand(_ => throw error));
        var target = new PageScopeNavigationTrackingLifetime();

        // Act
        var navigation = fixture.Session.StackNavigation;
        Func<Task> open = () => navigation.ReplaceStackAsync(new ShellPageRequest(_ =>
                ValueTask.FromResult(new ShellPageContent("other", Lifetime: target))))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        (await open.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(error);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        target.Released.Should().BeTrue();
        fixture.Section.NavigationStack.Should().Equal(root, top);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceStack_ErrorAfterCommit_ClearsHistoryAndRethrowsOriginal(bool onArrival)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        var message = new PageScopeNavigationTrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("message", Lifetime: message))));
        var top = new ContentPage();
        await section.PushAsync(top);
        var error = new FormatException();
        var target = new ContentPage();
        var targetLifetime = new PageScopeNavigationTrackingLifetime();
        if (onArrival)
        {
            target.NavigatedTo += (_, _) => throw error;
        }
        else
        {
            top.NavigatedFrom += (_, _) => throw error;
        }

        var events = new List<ShellNavigationEvent>();
        using var subscription = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        var navigation = fixture.Session.StackNavigation;
        Func<Task> open = () => navigation.ReplaceStackAsync(new ShellPageRequest(_ =>
                ValueTask.FromResult(new ShellPageContent(target, Lifetime: targetLifetime))))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        (await open.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(error);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        message.Released.Should().BeTrue();
        targetLifetime.Released.Should().BeFalse();
        section.NavigationStack.Should().Equal(target);
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        events.Select(item => item.GetType()).Should()
            .Equal(typeof(PageReplaced), typeof(PageRemoved), typeof(PageRemoved), typeof(NavigationFailed));
        events.OfType<NavigationFailed>().Single().Error.Should().BeSameAs(error);
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
    }
}
