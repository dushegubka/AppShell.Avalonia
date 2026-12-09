namespace AppShell.Avalonia.Tests.Navigation;

using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;

public sealed class PageResultTests
{
    [AvaloniaFact]
    public async Task PushForResultAsync_Confirmed_ReturnsTypedValueAfterPop()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var input = new FolderId(8);
        var selected = new FolderId(42);
        var (result, context) = await fixture.OpenPickerAsync<FolderId>(input);

        // Act
        var close = await context.CompleteAsync(selected);

        // Assert
        context.Input.Should().Be(input);
        close.Should().Be(NavigationResult.Completed);
        (await result).Should().Be(new ShellPageResult<FolderId>.Completed(selected));
        fixture.Section.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(fixture.Root);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PushForResultAsync_Back_ReturnsDismissed(bool useShellBack)
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var (result, _) = await fixture.OpenPickerAsync<FolderId>(new FolderId(8));

        // Act
        if (useShellBack)
        {
            await fixture.Session.Navigation.GoBackAsync();
        }
        else
        {
            await fixture.Section.PopAsync();
        }

        // Assert
        (await result).Should().Be(new ShellPageResult<FolderId>.Closed(ShellPageDismissal.Dismissed));
        fixture.Section.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(fixture.Root);
    }

    [AvaloniaFact]
    public async Task CompleteAsync_GuardRejectsThenAllows_CanRetryWithDifferentValue()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var canLeave = false;
        var (result, context) = await fixture.OpenPickerAsync<FolderId>(
            new FolderId(8), _ => ValueTask.FromResult(canLeave));

        // Act
        var rejected = await context.CompleteAsync(new FolderId(3));

        // Assert
        rejected.Should().Be(NavigationResult.Rejected);
        result.IsCompleted.Should().BeFalse();
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Picker);

        // Act
        canLeave = true;
        var confirmed = await context.CompleteAsync(new FolderId(7));

        // Assert
        confirmed.Should().Be(NavigationResult.Completed);
        (await result).Should().Be(new ShellPageResult<FolderId>.Completed(new FolderId(7)));
    }

    [AvaloniaFact]
    public async Task CancelAsync_FromInactiveTab_LeavesBothStacksIntactUntilItIsSelected()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var (result, context) = await fixture.OpenPickerAsync<int?>(new FolderId(8));
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Act
        var rejected = await context.CancelAsync();

        // Assert
        rejected.Should().Be(NavigationResult.Rejected);
        result.IsCompleted.Should().BeFalse();
        fixture.Other.NavigationStack.Should().ContainSingle();
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Picker);

        // Act
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("folders"));
        var cancelled = await context.CancelAsync();

        // Assert
        cancelled.Should().Be(NavigationResult.Completed);
        (await result).Should().Be(new ShellPageResult<int?>.Closed(ShellPageDismissal.Cancelled));
    }

    [AvaloniaFact]
    public async Task PushForResultAsync_SectionRemovedWhileInactive_ReturnsDismissed()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var (result, _) = await fixture.OpenPickerAsync<FolderId>(new FolderId(8));
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));

        // Act
        fixture.Shell.Items.Remove(fixture.Section);

        // Assert
        (await result).Should().Be(new ShellPageResult<FolderId>.Closed(ShellPageDismissal.Dismissed));
        fixture.Other.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task PushForResultAsync_WindowClosesWhileAwaiting_ReturnsHostClosed()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var (result, _) = await fixture.OpenPickerAsync<FolderId>(new FolderId(8));

        // Act
        fixture.Window.Close();

        // Assert
        (await result).Should().Be(new ShellPageResult<FolderId>.Closed(ShellPageDismissal.HostClosed));
    }

    [AvaloniaFact]
    public async Task PushForResultAsync_PushBlockedByGuard_ReturnsNotOpened()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        fixture.Root.Navigating += args =>
        {
            args.Cancel = true;
            return Task.CompletedTask;
        };

        // Act
        var result = await fixture.Session.PageResults.PushForResultAsync<FolderId, FolderId>(
            new FolderId(8), _ => new ShellPageContent(fixture.Picker));

        // Assert
        result.Should().Be(new ShellPageResult<FolderId>.NotOpened(NavigationResult.Rejected));
        fixture.Section.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(fixture.Root);
    }

    [AvaloniaFact]
    public async Task PushForResultAsync_EmptySection_ReturnsNotOpenedWithoutPushing()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var empty = new ShellSection { Id = "empty" };
        fixture.Shell.Items.Add(empty);
        await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("empty"));

        var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        empty.Pushed += (_, _) => pushed.TrySetResult();

        // Act
        var result = fixture.Session.PageResults.PushForResultAsync<FolderId, FolderId>(
            new FolderId(8), _ => new ShellPageContent(fixture.Picker));

        // Assert
        (await Task.WhenAny(result, pushed.Task)).Should().BeSameAs(result);
        (await result).Should().Be(new ShellPageResult<FolderId>.NotOpened(NavigationResult.NoHistory));
        empty.NavigationStack.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task PushForResultAsync_FactoryClearsRoot_ReturnsNotOpened()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Section.Pushed += (_, _) => pushed.TrySetResult();

        // Act
        var result = fixture.Session.PageResults.PushForResultAsync<FolderId, FolderId>(new FolderId(8), _ =>
        {
            fixture.Section.RemovePage(fixture.Root);
            return new ShellPageContent(fixture.Picker);
        });

        // Assert
        (await Task.WhenAny(result, pushed.Task)).Should().BeSameAs(result);
        (await result).Should().Be(new ShellPageResult<FolderId>.NotOpened(NavigationResult.NoHistory));
        fixture.Section.NavigationStack.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task CompleteAsync_SectionRemovedDuringGuard_DoesNotPopDetachedStack()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var guardEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowLeave = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (result, context) = await fixture.OpenPickerAsync<FolderId>(new FolderId(8), _ =>
        {
            guardEntered.TrySetResult();
            return new ValueTask<bool>(allowLeave.Task);
        });

        // Act
        var close = context.CompleteAsync(new FolderId(42));
        await guardEntered.Task;
        fixture.Shell.Items.Remove(fixture.Section);
        allowLeave.SetResult(true);

        // Assert
        (await close).Should().Be(NavigationResult.Rejected);
        (await result).Should().Be(new ShellPageResult<FolderId>.Closed(ShellPageDismissal.Dismissed));
        fixture.Section.NavigationStack.Should().Equal(fixture.Root, fixture.Picker);
    }

    [AvaloniaFact]
    public async Task PushForResultAsync_ReattachedDuringPush_StillReturnsFromOpenedPage()
    {
        // Arrange
        await using var fixture = new ShellFixture();
        var transition = new PausedTransition();
        fixture.Section.PageTransition = transition;
        ShellPageContext<FolderId, FolderId>? context = null;
        var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Section.Pushed += (_, _) => pushed.TrySetResult();

        // Act
        var result = fixture.Session.PageResults.PushForResultAsync<FolderId, FolderId>(new FolderId(8), pageContext =>
        {
            context = pageContext;
            return new ShellPageContent(fixture.Picker);
        });

        try
        {
            await Task.WhenAny(transition.Started, pushed.Task, result);
            transition.Started.IsCompleted.Should().BeTrue();
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Picker);
            fixture.Window.Content = null;
        }
        finally
        {
            transition.Finish();
        }

        fixture.Window.Content = fixture.Shell;
        fixture.Section.PageTransition = null;
        var close = await context!.CompleteAsync(new FolderId(42));

        // Assert
        close.Should().Be(NavigationResult.Completed);
        (await result).Should().Be(new ShellPageResult<FolderId>.Completed(new FolderId(42)));
        fixture.Section.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(fixture.Root);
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

    private readonly record struct FolderId(int Value);

    private sealed class ShellFixture : IAsyncDisposable
    {
        public ShellFixture()
        {
            Section = new ShellSection { Id = "folders", Content = Root };
            Other = new ShellSection { Id = "other", Content = new ContentPage { Content = "Other" } };
            Shell = new AppShell { Session = Session };
            Shell.Items.Add(Section);
            Shell.Items.Add(Other);
            Window = new Window { Width = 480, Height = 400, Content = Shell };
            Window.Styles.Add(new FluentTheme());
            Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
            Section.PageTransition = null;
        }

        public AppShellSession Session { get; } = new();
        public ContentPage Root { get; } = new() { Content = "Root" };
        public ContentPage Picker { get; } = new() { Content = "Picker" };
        public ShellSection Section { get; }
        public ShellSection Other { get; }
        public AppShell Shell { get; }
        public Window Window { get; }

        public async Task<(Task<ShellPageResult<TResult>> Result, ShellPageContext<FolderId, TResult> Context)>
            OpenPickerAsync<TResult>(FolderId input, Func<CancellationToken, ValueTask<bool>>? canLeave = null)
        {
            var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Section.Pushed += OnPushed;

            ShellPageContext<FolderId, TResult>? context = null;
            var result = Session.PageResults.PushForResultAsync<FolderId, TResult>(input, pageContext =>
            {
                context = pageContext;
                return new ShellPageContent(Picker, CanLeaveAsync: canLeave);
            });

            try
            {
                await Task.WhenAny(pushed.Task, result);
                Section.CurrentPage.Should().BeSameAs(Picker);
                result.IsCompleted.Should().BeFalse();
                return (result, context!);
            }
            finally
            {
                Section.Pushed -= OnPushed;
            }

            void OnPushed(object? sender, NavigationEventArgs args) => pushed.TrySetResult();
        }

        public async ValueTask DisposeAsync()
        {
            if (Window.IsVisible)
            {
                Window.Close();
            }

            await Session.DisposeAsync();
        }
    }
}
