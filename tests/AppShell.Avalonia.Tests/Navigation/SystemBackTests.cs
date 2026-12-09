namespace AppShell.Avalonia.Tests.Navigation;

using System.Collections.Specialized;
using System.Reflection;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class SystemBackTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Back_DismissesDialogThenInteractiveToastsAndLeavesPlainToast(bool useSystemBack)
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
            var first = session.Toasts.ShowAsync<string, string>("First draft",
                context => new TextBox { Text = context.Input });
            var second = session.Toasts.ShowAsync<string, string>("Second draft",
                context => new TextBox { Text = context.Input });
            var plain = session.Toasts.Show("Saved", TimeSpan.FromMinutes(1));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Assert.Equal(3, overlays.Toasts.Count);
            Assert.True(shell.BackCommand.CanExecute(null));

            var dialog = session.Dialogs.ShowAsync<string, bool>("Confirm", context => context.Input);
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Assert.True(await SendBackAsync());
            Assert.Equal(OverlayDismissal.Dismissed,
                Assert.IsType<OverlayResult<bool>.Closed>(await dialog.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
            Assert.False(second.IsCompleted);

            Assert.True(await SendBackAsync());
            Assert.Equal(OverlayDismissal.Dismissed,
                Assert.IsType<OverlayResult<string>.Closed>(await second.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
            Assert.False(first.IsCompleted);

            Assert.True(await SendBackAsync());
            Assert.Equal(OverlayDismissal.Dismissed,
                Assert.IsType<OverlayResult<string>.Closed>(await first.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
            Assert.False(shell.BackCommand.CanExecute(null));
            Assert.False(await SendBackAsync());
            Assert.False(plain.IsCompleted);
            Assert.Equal("Saved", Assert.Single(overlays.Toasts).Content);
            Assert.Same(root, Assert.Single(section.NavigationStack));
        }
        finally
        {
            window.Close();
        }

        async Task<bool> SendBackAsync()
        {
            if (!useSystemBack)
            {
                return await session.Navigation.GoBackAsync() == NavigationResult.Completed;
            }

            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(back);
            return back.Handled;
        }
    }

    [AvaloniaFact]
    public async Task Back_IgnoresAToastDismissedDuringTheCollectionNotification()
    {
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        var notifications = (INotifyCollectionChanged)host.Toasts;
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        bool? canGoBackAfterDismissal = null;
        window.Show();
        try
        {
            var first = session.Toasts.ShowAsync<string, string>("First", context => context.Input);
            Dispatcher.UIThread.RunJobs();
            Assert.True(session.Navigation.CanGoBack);

            notifications.CollectionChanged += DismissNewToast;
            var second = session.Toasts.ShowAsync<string, string>("Second", context => context.Input);
            await second.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.True(back.Handled);
            Assert.False(canGoBackAfterDismissal);
            var result = Assert.IsType<OverlayResult<string>.Closed>(await first.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Equal(OverlayDismissal.Dismissed, result.Reason);
            Assert.Empty(host.Toasts);
        }
        finally
        {
            notifications.CollectionChanged -= DismissNewToast;
            window.Close();
        }

        void DismissNewToast(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (args.Action == NotifyCollectionChangedAction.Add && args.NewItems?[0] is OverlayPresentation toast)
            {
                toast.DismissCommand.Execute(null);
                window.RaiseEvent(back);
                canGoBackAfterDismissal = session.Navigation.CanGoBack;
            }
        }
    }

    [AvaloniaFact]
    public async Task RepeatedPlatformBack_WhilePageWaitsForSiblingDialog_DismissesDialogWithoutPoppingPage()
    {
        await using var session = new AppShellSession();
        var root = new ContentPage();
        var section = new ShellSection { Id = "documents", Content = root };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var overlays = new AppShellOverlayHost { Session = session };
        var content = new Grid { Children = { shell, overlays } };
        var navigation = new TestSystemNavigation();
        var platform = PlatformFeatureProxy.CreateWindow(navigation.Feature);
        var window = new Window(platform) { Width = 480, Height = 400, Content = content };
        window.Styles.Add(new FluentTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            section.PageTransition = null;
            var dialogStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var guardResult =
                new TaskCompletionSource<OverlayResult<bool>>(TaskCreationOptions.RunContinuationsAsynchronously);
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

            var firstHandled = await Task.Run(navigation.RequestBack).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(firstHandled);
            await dialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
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
                var secondHandled = await Task.Run(navigation.RequestBack).WaitAsync(TimeSpan.FromSeconds(5));
                Assert.True(secondHandled);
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

    private sealed class TestSystemNavigation
    {
        private EventHandler<RoutedEventArgs>? _backRequested;

        public TestSystemNavigation()
        {
            Feature = PlatformFeatureProxy.Wrap<ISystemNavigationManagerImpl>(Invoke);
        }

        public ISystemNavigationManagerImpl Feature { get; }

        public bool RequestBack()
        {
            var args = new RoutedEventArgs();
            _backRequested?.Invoke(this, args);
            return args.Handled;
        }

        private object? Invoke(MethodInfo method, object?[]? args)
        {
            switch (method.Name)
            {
                case "add_" + nameof(TopLevel.BackRequested):
                    _backRequested += (EventHandler<RoutedEventArgs>)args![0]!;
                    break;
                case "remove_" + nameof(TopLevel.BackRequested):
                    _backRequested -= (EventHandler<RoutedEventArgs>)args![0]!;
                    break;
            }

            return null;
        }
    }
}
