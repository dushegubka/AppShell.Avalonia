namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;

public sealed class SessionAllocationTests
{
    [AvaloniaFact(Timeout = 10000)]
    public async Task CreateShell_WithAnExplicitSession_UsesLessMemoryThanCreatingAnImplicitOne()
    {
        // Arrange
        await using var shared = new AppShellSession();
        Measure(shared);
        Measure(null);

        // Act
        var supplied = Measure(shared);
        var implicitSession = Measure(null);

        // Assert
        supplied.Should().BeLessThan(implicitSession,
            "a shell supplied with a session should not pay for a second, unused navigator");
    }

    [AvaloniaFact(Timeout = 10000)]
    public async Task ClearSession_AfterSwitchingToAnExplicitOwner_RestoresOriginalNavigator()
    {
        // Arrange
        await using var shared = new AppShellSession();
        var shell = new AppShell();
        var original = shell.ShellNavigation;

        // Act
        shell.Session = shared;
        var overridden = shell.ShellNavigation;
        shell.Session = null;

        // Assert
        overridden.Should().BeSameAs(shared.Navigation);
        shell.ShellNavigation.Should().BeSameAs(original);
    }

    private static long Measure(AppShellSession? session)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 12; index++)
        {
            var shell = new AppShell();
            if (session is not null)
            {
                shell.Session = session;
            }

            GC.KeepAlive(shell.ShellNavigation);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
