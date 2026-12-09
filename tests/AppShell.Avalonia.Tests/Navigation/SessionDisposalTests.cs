namespace AppShell.Avalonia.Tests.Navigation;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;

public sealed class SessionDisposalTests
{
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
            Assert.Equal(NavigationResult.Completed, await session.Navigation.PushAsync(new ShellPageRequest(
                _ => ValueTask.FromResult(new ShellPageContent("draft", Lifetime: lifetime)))));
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
                Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(
                    () => session.DisposeAsync().AsTask()));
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

    private sealed class PageLifetime : IAsyncDisposable
    {
        public bool Released { get; private set; }

        public ValueTask DisposeAsync()
        {
            Released = true;
            return ValueTask.CompletedTask;
        }
    }
}
