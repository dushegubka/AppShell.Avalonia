namespace AppShell.Avalonia.Tests.Navigation.SectionReset;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.SectionReset.Support;

public sealed class SectionResetTests
{
    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ResetSectionAsync_WithModal_RespectsGuardAndCancellation(bool blockModalClose,
        bool cancelAfterModalClose)
    {
        await using var session = new AppShellSession();
        using var cancellation = new CancellationTokenSource();
        var root = new ContentPage { Content = "Root" };
        var section = new ShellSection { Id = "documents", Content = root };
        var shell = new AppShell { Session = session };
        shell.Items.Add(section);
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            section.PageTransition = null;
            section.ModalTransition = null;
            var detail = new ContentPage { Content = "Details" };
            var lifetime = new DetailLifetime();
            var request =
                new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(detail, Lifetime: lifetime)));
            Assert.Equal(NavigationResult.Completed, await session.Navigation.PushAsync(request));
            var modal = new ContentPage { Content = "Modal" };
            modal.Navigating += args =>
            {
                args.Cancel = blockModalClose;
                return Task.CompletedTask;
            };
            if (cancelAfterModalClose)
            {
                modal.NavigatedFrom += (_, _) => cancellation.Cancel();
            }

            await section.PushModalAsync(modal);
            Assert.Same(modal, Assert.Single(section.ModalStack));

            if (cancelAfterModalClose)
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    session.Navigation.ResetSectionAsync(new ShellSectionId("documents"), cancellation.Token));
                Assert.Empty(section.ModalStack);
                Assert.Equal(new Page[] { root, detail }, section.NavigationStack);
                Assert.False(lifetime.Released);
                return;
            }

            var result =
                await session.Navigation.ResetSectionAsync(new ShellSectionId("documents"), cancellation.Token);
            await session.WhenPagesReleasedAsync();

            if (blockModalClose)
            {
                Assert.Equal(NavigationResult.Rejected, result);
                Assert.Same(modal, Assert.Single(section.ModalStack));
                Assert.Equal(new Page[] { root, detail }, section.NavigationStack);
                Assert.False(lifetime.Released);
            }
            else
            {
                Assert.Equal(NavigationResult.Completed, result);
                Assert.Empty(section.ModalStack);
                Assert.Same(root, Assert.Single(section.NavigationStack));
                Assert.Equal("Root", session.Navigation.Current.CurrentContent);
                Assert.False(session.Navigation.CanGoBack);
                Assert.True(lifetime.Released);
            }
        }
        finally
        {
            window.Close();
        }
    }
}
