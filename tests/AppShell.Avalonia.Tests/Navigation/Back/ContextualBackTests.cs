namespace AppShell.Avalonia.Tests.Navigation.Back;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Tests.Navigation.Back.Support;

public sealed class ContextualBackTests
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
        window.Styles.Add(new ShellTheme());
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
        window.Styles.Add(new ShellTheme());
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
}
