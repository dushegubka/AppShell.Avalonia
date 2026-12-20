namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class ShellPanelVisibilityTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ActivePage_ControlsHeaderAndFooterIndependently_AndBackRestoresBoth(bool adaptive)
    {
        // Arrange
        await using var f = new LayoutFixture();
        var header = new Border { Height = 50 };
        var footer = new Border { Height = 30 };
        f.Shell.Header = header;
        f.Shell.Footer = footer;
        if (adaptive)
        {
            f.Shell.NavigationLayouts.Add(new NavigationLayout());
        }

        f.Resize(780);
        var original = f.Main.Bounds.Height;
        var page = new ContentPage();
        AppShell.SetIsHeaderVisible(page, false);

        // Act
        var result = await f.Session.Navigation.PushAsync(new ShellPageRequest(page))
            .WaitAsync(TimeSpan.FromSeconds(3));
        f.Resize(780);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Shell.IsHeaderEffectivelyVisible.Should().BeFalse();
        header.IsEffectivelyVisible.Should().BeFalse();
        f.Shell.IsNavigationEffectivelyVisible.Should().BeTrue();
        footer.IsEffectivelyVisible.Should().BeTrue();
        f.Main.Bounds.Height.Should().BeApproximately(original + 50, 1);
        AppShell.SetIsHeaderVisible(page, true);
        AppShell.SetIsFooterVisible(page, false);
        f.Resize(780);
        f.Shell.IsFooterEffectivelyVisible.Should().BeFalse();
        header.IsEffectivelyVisible.Should().BeTrue();
        footer.IsEffectivelyVisible.Should().BeFalse();
        f.Main.Bounds.Height.Should().BeApproximately(original + 30, 1);
        await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(3));
        f.Resize(780);
        AppShell.SetIsHeaderVisible(page, false);
        f.Shell.IsHeaderEffectivelyVisible.Should().BeTrue();
        f.Shell.IsFooterEffectivelyVisible.Should().BeTrue();
        f.Main.Bounds.Height.Should().BeApproximately(original, 1);
    }
}
