namespace AppShell.Avalonia.Tests.Navigation.Guards;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class CallbackCancellationTests
{
    [AvaloniaTheory]
    [InlineData(GuardedTransition.Back)]
    [InlineData(GuardedTransition.Push)]
    [InlineData(GuardedTransition.Replace)]
    [InlineData(GuardedTransition.PopTo)]
    [InlineData(GuardedTransition.Reset)]
    [InlineData(GuardedTransition.Select)]
    public async Task Cancel_DuringCanLeaveAsync_LateApprovalCannotChangeTheStack(GuardedTransition transition)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        using var cancel = new CancellationTokenSource();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var navigation = fixture.Session.Navigation;
        var timeout = PageScopeNavigationFixture.Timeout;
        var token = cancel.Token;
        var page = new ShellPageContent("draft", CanLeaveAsync: guardToken =>
        {
            entered.TrySetResult(guardToken);
            return new ValueTask<bool>(answer.Task);
        });
        (await navigation.PushAsync(page).WaitAsync(timeout)).Should().Be(NavigationResult.Completed);
        var original = fixture.Section.NavigationStack.ToArray();

        // Act
        var operation = transition switch
        {
            GuardedTransition.Back => navigation.GoBackAsync(token),
            GuardedTransition.Push => navigation.PushAsync(new ShellPageRequest("next"), token),
            GuardedTransition.Replace => navigation.ReplaceAsync(new ShellPageRequest("next"), token),
            GuardedTransition.PopTo => navigation.PopToAsync(fixture.RootScope, token),
            GuardedTransition.Reset => navigation.ResetSectionAsync(new ShellSectionId("main"), token),
            GuardedTransition.Select => navigation.SelectSectionAsync(new ShellSectionId("other"), token),
            _ => throw new ArgumentOutOfRangeException(nameof(transition))
        };
        CancellationToken observed;
        try
        {
            observed = await entered.Task.WaitAsync(timeout);
            await cancel.CancelAsync();
        }
        finally
        {
            answer.TrySetResult(true);
        }

        // Assert
        var wait = async () => await operation.WaitAsync(timeout);
        await wait.Should().ThrowAsync<OperationCanceledException>();
        observed.IsCancellationRequested.Should().BeTrue();
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.Section);
        fixture.Section.NavigationStack.Should().Equal(original);
        (await navigation.GoBackAsync().WaitAsync(timeout)).Should().Be(NavigationResult.Completed);
    }
}
