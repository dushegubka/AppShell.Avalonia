namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class OverlayHostBindingTests
{
    [AvaloniaFact]
    public async Task SessionAndRegion_WarnsOnlyWhenBothRemainSetAfterBindingsSettle()
    {
        // Arrange
        await using var session = new AppShellSession();
        var region = new NavigationRegion();
        var host = new AppShellOverlayHost { Session = session, Region = region };
        var window = new Window { Content = host };
        var previousSink = Logger.Sink;
        var warnings = new OverlayHostLogSink(host);
        Logger.Sink = warnings;

        try
        {
            // Act
            window.Show();
            host.Region = null;
            Dispatcher.UIThread.RunJobs();

            // Assert
            warnings.Messages.Should().BeEmpty();

            // Act
            host.Region = region;
            Dispatcher.UIThread.RunJobs();
            Dispatcher.UIThread.RunJobs();

            // Assert
            warnings.Messages.Should().ContainSingle().Which.Should().Contain("Session").And.Contain("Region");
        }
        finally
        {
            Logger.Sink = previousSink;
            window.Close();
        }
    }
}
