namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class NavigationDispatchTests
{
    [AvaloniaFact]
    public async Task Push_FromSelectedIndexChanged_OpensInNewSection()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var shell = fixture.Shell;
        var navigation = fixture.Session.Navigation;
        var second = fixture.OtherSection;
        Task<NavigationResult>? push = null;
        shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == SelectingItemsControl.SelectedIndexProperty && shell.SelectedIndex == 1)
            {
                push = navigation.PushAsync(new ShellPageRequest("detail"));
            }
        };

        // Act
        shell.SelectedIndex = 1;
        var result = await push!.WaitAsync(SectionAttachmentFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(1);
        second.StackDepth.Should().Be(2);
        navigation.Current.CurrentContent.Should().Be("detail");
    }

    [AvaloniaFact]
    public async Task SelectSection_FromSelectedContentChanged_ShowsFinalSection()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var shell = fixture.Shell;
        var navigation = fixture.Session.Navigation;
        var second = fixture.OtherSection;
        var last = new ShellSection
        {
            Id = "last",
            Header = "Last",
            Content = new ContentPage { Content = "Last" },
            PageTransition = null
        };
        shell.Items.Add(last);
        fixture.Window.UpdateLayout();
        Task<NavigationResult>? selection = null;
        shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == TabControl.SelectedContentProperty && ReferenceEquals(change.NewValue, second))
            {
                selection = navigation.SelectSectionAsync(new ShellSectionId("last"));
            }
        };

        // Act
        shell.SelectedItem = second;
        var result = await selection!.WaitAsync(SectionAttachmentFixture.Timeout);
        fixture.Window.UpdateLayout();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        shell.SelectedItem.Should().BeSameAs(last);
        shell.SelectedSection.Should().BeSameAs(last);
        shell.SelectedContent.Should().BeSameAs(last);
        last.IsAttachedToVisualTree().Should().BeTrue();
        second.IsAttachedToVisualTree().Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Push_WhileUiFactoryIsSuspended_BackgroundRequestRemainsSerializedOnUiThread()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var navigation = fixture.Session.Navigation;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var queued = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var onUiThread = false;
        var first = navigation.PushAsync(new ShellPageRequest(async token =>
        {
            entered.SetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent("first");
        }));

        // Act
        Task<NavigationResult> second;
        try
        {
            await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            second = Task.Run(() =>
            {
                var request = navigation.PushAsync(new ShellPageRequest(async _ =>
                {
                    var enteredOnUiThread = Dispatcher.UIThread.CheckAccess();
                    await Task.Yield();
                    onUiThread = enteredOnUiThread && Dispatcher.UIThread.CheckAccess();
                    return new ShellPageContent("second");
                }));
                queued.SetResult();
                return request;
            });
            await queued.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            second.IsCompleted.Should().BeFalse();
            fixture.Section.StackDepth.Should().Be(1);
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        var results = await Task.WhenAll(first, second).WaitAsync(PageScopeNavigationFixture.Timeout);
        results.Should().Equal(NavigationResult.Completed, NavigationResult.Completed);
        onUiThread.Should().BeTrue();
        fixture.Section.StackDepth.Should().Be(3);
        navigation.Current.CurrentContent.Should().Be("second");
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task SelectSection_AfterQueuedUiWork_DoesNotOvertakeTheEarlierRequest()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var shell = fixture.Shell;
        var earlier = Dispatcher.UIThread.InvokeAsync(() => shell.SelectedSection);

        // Act
        var pending = navigation.SelectSectionAsync(new ShellSectionId("other"));
        var observed = await earlier.GetTask().WaitAsync(SectionAttachmentFixture.Timeout);
        var result = await pending.WaitAsync(SectionAttachmentFixture.Timeout);

        // Assert
        observed.Should().BeSameAs(fixture.Section);
        result.Should().Be(NavigationResult.Completed);
        shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Push_CanceledInTheSameUiTurn_DoesNotStartFactoryOrBlockNextRequest()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        using var cancel = new CancellationTokenSource();
        var invoked = false;
        var navigation = fixture.Session.Navigation;
        var request = new ShellPageRequest(_ =>
        {
            invoked = true;
            return ValueTask.FromResult(new ShellPageContent("canceled"));
        });

        // Act
        var pending = navigation.PushAsync(request, cancel.Token);
        cancel.Cancel();
        var next = navigation.PushAsync(new ShellPageRequest("next"));

        // Assert
        var wait = () => pending.WaitAsync(SectionAttachmentFixture.Timeout);
        var error = await wait.Should().ThrowAsync<OperationCanceledException>();
        error.Which.CancellationToken.Should().Be(cancel.Token);
        invoked.Should().BeFalse();
        (await next.WaitAsync(SectionAttachmentFixture.Timeout)).Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(2);
        navigation.Current.CurrentContent.Should().Be("next");
    }

    [AvaloniaTheory(Timeout = 15000)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_CanceledBeforeAdmission_DoesNotAffectTheNextRequest(bool busy)
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var first = busy ? navigation.PushAsync(new ShellPageRequest("first")) : null;
        var token = new CancellationToken(canceled: true);

        // Act
        var canceled = navigation.PushAsync(new ShellPageRequest("canceled"), token);
        var next = navigation.PushAsync(new ShellPageRequest("next"));

        // Assert
        var wait = () => canceled.WaitAsync(SectionAttachmentFixture.Timeout);
        var error = await wait.Should().ThrowAsync<OperationCanceledException>();
        error.Which.CancellationToken.Should().Be(token);
        if (first is not null)
        {
            (await first.WaitAsync(SectionAttachmentFixture.Timeout)).Should().Be(NavigationResult.Completed);
        }

        (await next.WaitAsync(SectionAttachmentFixture.Timeout)).Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(busy ? 3 : 2);
        navigation.Current.CurrentContent.Should().Be("next");
    }

    [AvaloniaFact(Timeout = 15000)]
    public async Task Push_SuspendedFactoryThrows_QueuedRequestKeepsItsOwnArguments()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var error = new InvalidOperationException();
        var first = new ShellPageRequest(async _ =>
        {
            await Task.Yield();
            throw error;
        });

        // Act
        var pending = navigation.PushAsync(first);
        var next = navigation.PushAsync(new ShellPageRequest("next"));

        // Assert
        var wait = () => pending.WaitAsync(SectionAttachmentFixture.Timeout);
        var failure = await wait.Should().ThrowAsync<InvalidOperationException>();
        failure.Which.Should().BeSameAs(error);
        (await next.WaitAsync(SectionAttachmentFixture.Timeout)).Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(2);
        navigation.Current.CurrentContent.Should().Be("next");
    }
}
