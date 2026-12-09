namespace AppShell.Avalonia.Tests.Navigation;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class SystemBackTests
{
    [AvaloniaFact]
    public async Task RepeatedBack_WhilePageWaitsForSiblingDialog_DismissesDialogWithoutPoppingPage()
    {
        await using var session = new AppShellSession();
        var root = new ContentPage();
        var section = new ShellSection { Id = "documents", Content = root };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var overlays = new AppShellOverlayHost { Session = session };
        var content = new Grid { Children = { shell, overlays } };
        var window = new Window { Width = 480, Height = 400, Content = content };
        window.Styles.Add(new FluentTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            section.PageTransition = null;
            var dialogStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var guardResult = new TaskCompletionSource<OverlayResult<bool>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var request = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent("draft",
                CanLeaveAsync: async token =>
                {
                    var result = await session.Dialogs.ShowAsync<string, bool>("Discard changes?", context =>
                    {
                        dialogStarted.SetResult();
                        return context.Input;
                    }, token);
                    guardResult.SetResult(result);
                    return result is OverlayResult<bool>.Completed { Value: true };
                })));
            Assert.Equal(NavigationResult.Completed, await session.Navigation.PushAsync(request));
            var draft = section.NavigationStack[^1];

            var first = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(first);
            await dialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(first.Handled);
            Assert.True(overlays.HasDialog);

            var backFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void ObserveBackCompletion(object? sender, EventArgs args)
            {
                if (shell.BackCommand.CanExecute(null))
                {
                    backFinished.TrySetResult();
                }
            }

            shell.BackCommand.CanExecuteChanged += ObserveBackCompletion;
            try
            {
                var second = new RoutedEventArgs(TopLevel.BackRequestedEvent);
                window.RaiseEvent(second);
                Assert.True(second.Handled);
                Assert.False(overlays.HasDialog);
                var result = await guardResult.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Equal(OverlayDismissal.Dismissed, Assert.IsType<OverlayResult<bool>.Closed>(result).Reason);
                await backFinished.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Equal(new Page[] { root, draft }, section.NavigationStack);
            }
            finally
            {
                shell.BackCommand.CanExecuteChanged -= ObserveBackCompletion;
            }
        }
        finally
        {
            window.Close();
        }
    }
}
