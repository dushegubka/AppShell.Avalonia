namespace AppShell.Avalonia.Tests.Navigation;

using System.Collections.Specialized;
using System.Reflection;
using System.Windows.Input;
using AwesomeAssertions;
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
    public async Task ContextualBack_ConsumesSelectionBeforeLeaveGuardAndSupportsRoot(bool system)
    {
        // Arrange
        await using var session = new AppShellSession();
        var root = new ContentPage();
        var section = new ShellSection { Id = "docs", Content = root, PageTransition = null };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var host = new AppShellOverlayHost { Session = session, Content = shell };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new FluentTheme());
        shell.Theme = (ControlTheme)window.FindResource(typeof(TabControl))!;
        window.Show();
        try
        {
            var command = new SelectionCommand();
            AppShell.SetBackHandler(root, command);
            shell.BackCommand.CanExecute(null).Should().BeFalse();
            command.Select();
            shell.BackCommand.CanExecute(null).Should().BeTrue();
            await BackAsync();
            command.Count.Should().Be(1);
            shell.BackCommand.CanExecute(null).Should().BeFalse();

            var page = new ContentPage();
            AppShell.SetBackHandler(page, command);
            var leaves = 0;
            var request = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(page,
                CanLeaveAsync: _ => ValueTask.FromResult(++leaves > 0))));
            (await session.Navigation.PushAsync(request)).Should().Be(NavigationResult.Completed);
            command.Select();
            var dialog = session.Dialogs.ConfirmAsync("Continue?");
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            // Act
            await BackAsync();
            (await dialog.WaitAsync(TimeSpan.FromSeconds(3))).Should().BeFalse();
            command.Count.Should().Be(1);
            await BackAsync();

            // Assert
            command.Count.Should().Be(2);
            section.CurrentPage.Should().BeSameAs(page);
            leaves.Should().Be(0);
            await BackAsync();
            leaves.Should().Be(1);
            section.CurrentPage.Should().BeSameAs(root);
        }
        finally
        {
            window.Close();
        }

        async Task BackAsync()
        {
            if (system)
            {
                var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
                window.RaiseEvent(args);
                args.Handled.Should().BeTrue();
            }
            else
            {
                (await session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
            }

            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
        }
    }

    [AvaloniaFact]
    public async Task NativeBack_HeaderPopRunsSelectionBeforeGuard()
    {
        // Arrange
        await using var session = new AppShellSession();
        var root = new ContentPage();
        var section = new ShellSection { Id = "docs", Content = root, PageTransition = null };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new FluentTheme());
        shell.Theme = (ControlTheme)window.FindResource(typeof(TabControl))!;
        window.Show();
        try
        {
            var command = new SelectionCommand();
            var page = new ContentPage();
            var leaves = 0;
            await session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
                new ShellPageContent(page, CanLeaveAsync: _ => ValueTask.FromResult(++leaves > 0)))));
            AppShell.SetBackHandler(page, command);
            command.Select();

            // Act
            await section.PopAsync();

            // Assert
            command.Count.Should().Be(1);
            leaves.Should().Be(0);
            section.CurrentPage.Should().BeSameAs(page);
            await section.PopAsync();
            leaves.Should().Be(1);
            section.CurrentPage.Should().BeSameAs(root);
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class SelectionCommand : ICommand
    {
        private bool _selected;
        public int Count { get; private set; }
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => _selected;

        public void Select()
        {
            _selected = true;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Execute(object? parameter)
        {
            Count++;
            _selected = false;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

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
