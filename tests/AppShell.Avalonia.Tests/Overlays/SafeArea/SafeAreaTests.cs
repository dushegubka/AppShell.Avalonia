namespace AppShell.Avalonia.Tests.Overlays.SafeArea;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Tests.Overlays.SafeArea.Support;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class SafeAreaTests
{
    [AvaloniaFact]
    public void Reattach_AfterWindowChange_UsesOnlyCurrentInsets()
    {
        // Arrange
        var first = new TestInsets();
        var second = new TestInsets();
        first.Change(new Thickness(0, 20, 0, 3));
        var padding = new Thickness(5, 6, 7, 8);
        second.Change(padding);
        var host = new AppShellOverlayHost { ApplySafeAreaPadding = true };
        var original = new Window(PlatformFeatureProxy.CreateWindow(first.Feature)) { Content = host };
        var next = new Window(PlatformFeatureProxy.CreateWindow(second.Feature));
        try
        {
            original.Show();
            host.SafeAreaPadding.Should().Be(new Thickness(0, 20, 0, 3));

            // Act
            original.Content = null;
            next.Content = host;
            next.Show();
            first.Change(new Thickness(40));

            // Assert
            host.SafeAreaPadding.Should().Be(padding);
            host.ApplySafeAreaPadding = false;
            host.SafeAreaPadding.Should().Be(default(Thickness));
            second.Change(new Thickness(15));
            host.ApplySafeAreaPadding = true;
            host.SafeAreaPadding.Should().Be(new Thickness(15));
        }
        finally
        {
            next.Close();
            original.Close();
        }
    }

    [AvaloniaFact]
    public void OverlayHost_TracksPlatformInsetsUntilDetached()
    {
        var insets = new TestInsets();
        var platformWithInsets = PlatformFeatureProxy.CreateWindow(insets.Feature);
        var host = new AppShellOverlayHost();
        TopLevel.SetAutoSafeAreaPadding(host, false);
        var window = new Window(platformWithInsets) { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(AppShellOverlayHost)));
        var portrait = new Thickness(0, 24, 0, 16);
        var landscape = new Thickness(28, 0, 12, 8);
        insets.Change(portrait);

        window.Show();
        try
        {
            var surface = Assert.IsType<Grid>(Assert.Single(host.GetVisualChildren()));
            Assert.Equal(default, surface.Margin);
            Assert.Equal(new Rect(host.Bounds.Size), surface.Bounds);

            host.ApplySafeAreaPadding = true;
            window.UpdateLayout();
            Assert.Equal(portrait, host.SafeAreaPadding);
            Assert.Equal(portrait, surface.Margin);
            Assert.Equal(new Rect(0, 24, host.Bounds.Width, host.Bounds.Height - 40), surface.Bounds);

            insets.Change(landscape);
            window.UpdateLayout();
            Assert.Equal(landscape, host.SafeAreaPadding);
            Assert.Equal(landscape, surface.Margin);
            Assert.Equal(new Rect(28, 0, host.Bounds.Width - 40, host.Bounds.Height - 8), surface.Bounds);
            Assert.True(insets.HasSubscriber(host));

            window.Content = null;
            window.UpdateLayout();
            Assert.False(insets.HasSubscriber(host));
            insets.Change(portrait);
            Assert.Equal(default, host.SafeAreaPadding);
        }
        finally
        {
            window.Close();
        }
    }
}
