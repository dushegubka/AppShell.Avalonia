namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

public sealed class SessionDisposalTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EndingPageOwnership_WhileNativeGuardWaits_PreventsPush(bool disposeSession)
    {
        await using var session = new AppShellSession();
        var root = new ContentPage();
        var section = new ShellSection { Id = "documents", Content = root };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new FluentTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        var enteredGuard = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishGuard = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new PageLifetime();
        root.Navigating += async _ =>
        {
            enteredGuard.TrySetResult();
            await finishGuard.Task;
        };
        window.Show();
        try
        {
            var push = session.Navigation.PushAsync(new ShellPageRequest(_ =>
                ValueTask.FromResult(new ShellPageContent("draft", Lifetime: lifetime))));
            await enteredGuard.Task.WaitAsync(TimeSpan.FromSeconds(5));

            if (disposeSession)
            {
                await session.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1));
            }
            else
            {
                shell.Items.Remove(section);
                await session.WhenPagesReleasedAsync().WaitAsync(TimeSpan.FromSeconds(1));
            }

            Assert.True(lifetime.Released);
            Assert.False(push.IsCompleted);

            finishGuard.TrySetResult();
            Assert.Equal(disposeSession ? NavigationResult.HostUnavailable : NavigationResult.Rejected,
                await push.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Same(root, Assert.Single(section.NavigationStack));
        }
        finally
        {
            finishGuard.TrySetResult();
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task DisposeAsync_WaitsForResourceReturnedByPendingFactory()
    {
        await using var session = new AppShellSession();
        var root = new ContentPage();
        var section = new ShellSection { Id = "documents", Content = root };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new FluentTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishFactory = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new PageLifetime();
        window.Show();
        try
        {
            var push = session.Navigation.PushAsync(new ShellPageRequest(async token =>
            {
                using var registration = token.Register(() => cancelled.TrySetResult());
                started.TrySetResult();
                await finishFactory.Task;
                return new ShellPageContent("draft", Lifetime: lifetime);
            }));
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

            var dispose = session.DisposeAsync().AsTask();
            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Assert.ThrowsAsync<TimeoutException>(() => dispose.WaitAsync(TimeSpan.FromMilliseconds(250)));

            finishFactory.TrySetResult();
            await dispose.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(lifetime.Released);
            Assert.Equal(NavigationResult.HostUnavailable, await push.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Same(root, Assert.Single(section.NavigationStack));
        }
        finally
        {
            finishFactory.TrySetResult();
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task DisposeAsync_WhenNavigationSubscriberThrows_StillReleasesPageResources()
    {
        await using var session = new AppShellSession();
        var section = new ShellSection { Id = "documents", Content = new ContentPage() };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new FluentTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            section.PageTransition = null;
            var lifetime = new PageLifetime();
            Assert.Equal(NavigationResult.Completed,
                await session.Navigation.PushAsync(new ShellPageRequest(_ =>
                    ValueTask.FromResult(new ShellPageContent("draft", Lifetime: lifetime)))));
            var failure = new InvalidOperationException("Subscriber failed.");

            void ThrowOnDetach(object? sender, NavigationSnapshot snapshot)
            {
                if (snapshot.Section is null)
                {
                    throw failure;
                }
            }

            session.Navigation.Changed += ThrowOnDetach;
            try
            {
                Assert.Same(failure,
                    await Assert.ThrowsAsync<InvalidOperationException>(() => session.DisposeAsync().AsTask()));
            }
            finally
            {
                session.Navigation.Changed -= ThrowOnDetach;
            }

            Assert.True(lifetime.Released);
        }
        finally
        {
            window.Close();
        }
    }
}
