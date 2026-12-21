namespace AppShell.Avalonia.Tests.Navigation.Windows;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Windows;

public sealed class ShellWindowsTests
{
    [AvaloniaFact]
    public async Task Open_VetoedClose_CompletesOnlyAfterActualClose()
    {
        // Arrange
        static void Veto(object? sender, WindowClosingEventArgs args) => args.Cancel = true;

        var window = new Window();
        window.Closing += Veto;
        var windows = new ShellWindows<int>((_, _) => window);
        windows.Open(1, out var whenClosed);

        try
        {
            // Act
            window.Close();

            // Assert
            whenClosed.IsCompleted.Should().BeFalse();
            windows.Sessions.Should().ContainSingle();
        }
        finally
        {
            window.Closing -= Veto;
            window.Close();
        }

        await whenClosed.WaitAsync(TimeSpan.FromSeconds(5));
        windows.Sessions.Should().BeEmpty();
    }

    [AvaloniaFact]
    public void Open_TwoRequests_UsesIndependentSessionsAndReleasesClosedWindow()
    {
        // Arrange
        var opened = new List<Window>();
        var windows = new ShellWindows<int>((id, session) =>
        {
            var window = new Window { DataContext = session, Tag = id };
            opened.Add(window);
            return window;
        });

        try
        {
            // Act
            var first = windows.Open(3);
            var second = windows.Open(7);
            opened[0].Close();

            // Assert
            first.Should().NotBeSameAs(second);
            windows.Sessions.Should().ContainSingle().Which.Should().BeSameAs(second);
            opened[1].Tag.Should().Be(7);
            opened[1].DataContext.Should().BeSameAs(second);
        }
        finally
        {
            foreach (var window in opened.Where(item => item.IsVisible))
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void Open_FactoryFailure_DoesNotKeepSession()
    {
        // Arrange
        var windows = new ShellWindows<int>((_, _) => throw new InvalidOperationException());

        // Act
        Action open = () => windows.Open(1);

        // Assert
        open.Should().Throw<InvalidOperationException>();
        windows.Sessions.Should().BeEmpty();
    }

    [AvaloniaFact]
    public void OpenCommand_TypedParameter_CreatesOnlyRequestedWindow()
    {
        // Arrange
        Window? preview = null;
        var windows = new ShellWindows<int>((id, _) => preview = new Window { Tag = id });
        var open = windows.OpenCommand;
        try
        {
            // Act
            open.CanExecute("7").Should().BeFalse();
            open.Execute("7");
            windows.Sessions.Should().BeEmpty();
            open.CanExecute(7).Should().BeTrue();
            open.Execute(7);

            // Assert
            windows.Sessions.Should().ContainSingle();
            preview!.Tag.Should().Be(7);
            preview.IsVisible.Should().BeTrue();
        }
        finally
        {
            preview?.Close();
        }
    }

    [AvaloniaFact]
    public void Window_OpenedThrows_NoOrphanWindow()
    {
        // Arrange
        var window = new Window();
        window.Opened += (_, _) => throw new InvalidOperationException();
        var windows = new ShellWindows<int>((_, _) => window);
        try
        {
            // Act
            Action show = () => windows.Open(4);
            show.Should().Throw<InvalidOperationException>();

            // Assert
            (windows.Sessions.Count, window.IsVisible).Should().Be((0, false));
        }
        finally
        {
            if (window.IsVisible)
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void Sessions_OpeningAnotherWindow_PreservesExistingSnapshot()
    {
        // Arrange
        var opened = new List<Window>();
        var windows = new ShellWindows<int>((id, _) =>
        {
            var window = new Window { Tag = id };
            opened.Add(window);
            return window;
        });
        try
        {
            windows.Open(1);
            windows.Open(2);
            var snapshot = windows.Sessions;
            using var sessions = snapshot.GetEnumerator();
            sessions.MoveNext().Should().BeTrue();

            // Act
            windows.Open(3);
            var hasNext = sessions.MoveNext();

            // Assert
            hasNext.Should().BeTrue();
            snapshot.Should().HaveCount(2);
            windows.Sessions.Should().HaveCount(3);
        }
        finally
        {
            foreach (var window in opened)
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void Open_FailedWindowVetoesClose_SessionRemainsOwnedUntilClosed()
    {
        // Arrange
        static void Veto(object? sender, WindowClosingEventArgs args) => args.Cancel = true;

        var window = new Window();
        window.Opened += (_, _) => throw new FormatException();
        window.Closing += Veto;
        var windows = new ShellWindows<int>((_, _) => window);
        try
        {
            // Act
            Action open = () => windows.Open(3);
            open.Should().Throw<FormatException>();

            // Assert
            window.IsVisible.Should().BeTrue();
            windows.Sessions.Should().ContainSingle();
        }
        finally
        {
            window.Closing -= Veto;
            window.Close();
        }

        windows.Sessions.Should().BeEmpty();
    }

    [AvaloniaFact]
    public void Open_AlreadyClosedWindow_DoesNotLeaveASession()
    {
        // Arrange
        var window = new Window();
        window.Show();
        window.Close();
        var windows = new ShellWindows<int>((_, _) => window);

        // Act
        Action open = () => windows.Open(1);

        // Assert
        open.Should().Throw<InvalidOperationException>();
        windows.Sessions.Should().BeEmpty();
    }
}
