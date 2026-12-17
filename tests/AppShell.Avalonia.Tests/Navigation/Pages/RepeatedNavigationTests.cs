namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class RepeatedNavigationTests
{
    [AvaloniaTheory]
    [InlineData(ShellPageReuse.AlwaysPush, 2)]
    [InlineData(ShellPageReuse.ReuseCurrent, 1)]
    [InlineData(ShellPageReuse.PopToExisting, 1)]
    [InlineData(ShellPageReuse.AlwaysPush, 1, ShellPageDuplicatePolicy.Ignore)]
    [InlineData(ShellPageReuse.AlwaysPush, 1, ShellPageDuplicatePolicy.Join)]
    [InlineData(ShellPageReuse.AlwaysPush, 1, ShellPageDuplicatePolicy.Reject)]
    public async Task DoubleClick_WhileFactoryIsPending_UsesTheRequestedPolicy(ShellPageReuse reuse, int expected,
        ShellPageDuplicatePolicy policy = ShellPageDuplicatePolicy.Allow)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var button = new Button { Content = "Open" };
        fixture.Section.CurrentPage.Should().BeOfType<ContentPage>().Which.Content = button;
        fixture.Window.UpdateLayout();
        var position = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2),
            fixture.Window)!.Value;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = new List<Task<NavigationResult>>();
        var created = 0;
        var navigation = fixture.Session.Navigation;
        button.Click += (_, _) => attempts.Add(navigation.PushAsync(new ShellPageRequest(async token =>
        {
            created++;
            started.TrySetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent(new ContentPage());
        })
        {
            Options = new PageOptions { Key = new ShellPageKey(42), Reuse = reuse, DuplicatePolicy = policy }
        }));

        // Act
        try
        {
            Click();
            await started.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            fixture.Section.IsNavigating.Should().BeFalse();
            Click();
            attempts.Should().HaveCount(2);
            attempts[1].IsCompleted.Should()
                .Be(policy is ShellPageDuplicatePolicy.Ignore or ShellPageDuplicatePolicy.Reject);
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        var results = await Task.WhenAll(attempts).WaitAsync(PageScopeNavigationFixture.Timeout);
        results.Should().Equal(NavigationResult.Completed,
            policy switch
            {
                ShellPageDuplicatePolicy.Ignore => NavigationResult.Ignored,
                ShellPageDuplicatePolicy.Reject => NavigationResult.Rejected,
                _ => NavigationResult.Completed
            });
        created.Should().Be(expected);
        fixture.Section.NavigationStack.Should().HaveCount(1 + expected);

        void Click()
        {
            fixture.Window.MouseDown(position, MouseButton.Left);
            fixture.Window.MouseUp(position, MouseButton.Left);
        }
    }
}
