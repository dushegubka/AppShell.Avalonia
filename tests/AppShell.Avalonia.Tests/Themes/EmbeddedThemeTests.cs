namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Embedding;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using global::Avalonia;
using global::AppShell.Avalonia.Themes;

public sealed class EmbeddedThemeTests
{
    [AvaloniaFact]
    public void EmbeddedRoot_UsesSurfaceAndProvidesPopupLayer()
    {
        // Arrange
        var button = new Button();
        // Headless does not implement CreateEmbeddableTopLevel. Supply its window backend to the real root.
        using var root = new EmbeddableControlRoot(PlatformManager.CreateWindow());
        root.Styles.Add(new ShellTheme());
        root.Content = button;

        // Act
        root.Prepare();
        root.ApplyTemplate();

        // Assert
        OverlayLayer.GetOverlayLayer(button).Should().NotBeNull();
        root.Background.Should().NotBeNull();
    }

    [AvaloniaFact]
    public void MenuItem_HitBetweenCaptionAndEdge_IsInsideTheRow()
    {
        // Arrange
        var item = new MenuItem { Header = "Example" };
        var window = new Window { Width = 240, Height = 50 };
        window.Styles.Add(new ShellTheme());
        window.Content = item;
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);

            // Act
            var point = new Point(item.Bounds.Width - 5, item.Bounds.Height / 2);
            var hit = item.InputHitTest(point);

            // Assert
            hit.Should().NotBeNull($"the entire {item.Bounds} row must be clickable");
        }
        finally
        {
            window.Close();
        }
    }
}
