namespace AppShell.Avalonia.Tests.Navigation.Windows;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Windows;

public sealed class ShellWindowsTests
{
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
}
