namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

public sealed class OverlayThemeTests
{
    [AvaloniaTheory]
    [InlineData(false, ToastSwipeDirection.Auto, 80)]
    [InlineData(true, ToastSwipeDirection.Left, -80)]
    public async Task Swipe_DismissesOnlyTheTouchedToast(bool positioned, ToastSwipeDirection direction, int distance)
    {
        // Arrange
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session, ToastSwipeDirection = direction };
        var window = new Window { Width = 600, Height = 450, Content = host };
        window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = (ControlTheme)window.FindResource(typeof(AppShellOverlayHost))!;
        window.Show();
        try
        {
            var another = session.Toasts.ShowAsync("Other", TimeSpan.FromMinutes(1));
            var selected = positioned
                ? session.Toasts.ShowAtAsync(new Point(180, 90), "Selected notification", TimeSpan.FromMinutes(1))
                : session.Toasts.ShowAsync("Selected notification", TimeSpan.FromMinutes(1));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            var label = host.GetVisualDescendants().OfType<TextBlock>()
                .Single(item => item.Text == "Selected notification");
            var point = label.TranslatePoint(new Point(42, 8), window)!.Value;

            // Act
            Swipe(-distance);
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            selected.IsCompleted.Should().BeFalse();
            Swipe(distance);

            // Assert
            (await selected.WaitAsync(TimeSpan.FromSeconds(3))).Should().Be(OverlayDismissal.Dismissed);
            another.IsCompleted.Should().BeFalse();
            host.Toasts.Should().ContainSingle().Which.Content.Should().Be("Other");

            void Swipe(int delta)
            {
                using var pointer = window.TouchBegin(point);
                window.TouchMove(pointer, point + new Vector(delta, 0));
                window.TouchEnd(pointer, point + new Vector(delta, 0));
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DefaultDialog_UsesThemeSurfaceAndHostResourceOverrides(bool overrideTheme)
    {
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window
        {
            Width = 480,
            Height = 400,
            Content = host,
            RequestedThemeVariant = ThemeVariant.Light
        };
        var application = Application.Current!;
        var baseTheme = new ShellTheme();
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        var overlayTheme = new ResourceInclude(theme) { Source = theme };

        if (overrideTheme)
        {
            host.Resources.ThemeDictionaries.Add(ThemeVariant.Light,
                new ResourceDictionary { ["AppShell.Overlay.SurfaceBrush"] = Brushes.Linen });
            host.Resources.ThemeDictionaries.Add(ThemeVariant.Dark,
                new ResourceDictionary { ["AppShell.Overlay.SurfaceBrush"] = Brushes.Navy });
            host.Resources["AppShell.Overlay.DialogMargin"] = new Thickness(30);
            host.Resources["AppShell.Overlay.ToastMargin"] = new Thickness(24);
            host.Resources["AppShell.Overlay.ToastSpacing"] = 20d;
        }

        application.Styles.Add(baseTheme);
        application.Resources.MergedDictionaries.Add(overlayTheme);
        try
        {
            host.Theme = Assert.IsType<ControlTheme>(application.FindResource(typeof(AppShellOverlayHost)));
            window.Show();
            var pending = session.Dialogs.ConfirmAsync("Apply changes?");
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            var presenter = Assert.Single(host.GetVisualDescendants().OfType<ContentPresenter>(),
                control => ReferenceEquals(control.Content, host.Dialog));
            var surface = Assert.IsType<Border>(Assert.Single(presenter.GetVisualChildren()));
            var toastList = Assert.Single(host.GetVisualDescendants().OfType<ItemsControl>(),
                control => control.Name == "ToastPresenter");

            var light = overrideTheme ? Brushes.Linen : GetThemeSurface(window);
            Assert.Equal(light.Color, Assert.IsAssignableFrom<ISolidColorBrush>(surface.Background).Color);
            Assert.Equal(new Thickness(overrideTheme ? 30 : 16), presenter.Margin);
            Assert.Equal(new Thickness(overrideTheme ? 24 : 12), toastList.Margin);
            Assert.Equal(overrideTheme ? 20d : 8d, Assert.IsType<StackPanel>(toastList.ItemsPanelRoot).Spacing);

            window.RequestedThemeVariant = ThemeVariant.Dark;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            var dark = overrideTheme ? Brushes.Navy : GetThemeSurface(window);
            Assert.NotEqual(light.Color, dark.Color);
            Assert.Equal(dark.Color, Assert.IsAssignableFrom<ISolidColorBrush>(surface.Background).Color);

            var custom = new ThemeVariant("Custom", inheritVariant: null);
            var customBrush = new SolidColorBrush(Colors.AliceBlue, opacity: 0.8);
            window.Resources.ThemeDictionaries.Add(custom,
                new ResourceDictionary { ["SystemControlBackgroundAltHighBrush"] = customBrush });
            window.RequestedThemeVariant = custom;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            Assert.Same(customBrush, surface.Background);

            surface.Resources["SystemControlBackgroundAltHighBrush"] = Colors.DarkSlateBlue;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            Assert.Equal(Colors.DarkSlateBlue, Assert.IsAssignableFrom<ISolidColorBrush>(surface.Background).Color);

            host.Dialog!.DismissCommand.Execute(null);
            Assert.False(await pending.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        finally
        {
            window.Close();
            application.Resources.MergedDictionaries.Remove(overlayTheme);
            application.Styles.Remove(baseTheme);
        }
    }

    [AvaloniaTheory]
    [InlineData(ToastCorner.TopLeft, HorizontalAlignment.Left, VerticalAlignment.Top, 0, 0)]
    [InlineData(ToastCorner.TopRight, HorizontalAlignment.Right, VerticalAlignment.Top, 90, 75)]
    [InlineData(ToastCorner.BottomLeft, HorizontalAlignment.Left, VerticalAlignment.Bottom, 90, 75)]
    [InlineData(ToastCorner.BottomRight, HorizontalAlignment.Right, VerticalAlignment.Bottom, 90, 75)]
    public async Task ToastCorner_DoesNotMoveToastWithExplicitCoordinates(
        ToastCorner corner, HorizontalAlignment horizontal, VerticalAlignment vertical, double x, double y)
    {
        // Arrange
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session, ToastCorner = corner };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        window.Show();
        try
        {
            // Act
            var point = new Point(x, y);
            _ = session.Toasts.ShowAsync("Corner toast", duration: TimeSpan.FromMinutes(1));
            _ = session.Toasts.ShowAtAsync(point, "Positioned toast", duration: TimeSpan.FromMinutes(1));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            // Assert
            var cornerPresenter = host.GetVisualDescendants().OfType<ItemsControl>()
                .Should().ContainSingle(control => control.Name == "ToastPresenter").Which;
            cornerPresenter.HorizontalAlignment.Should().Be(horizontal);
            cornerPresenter.VerticalAlignment.Should().Be(vertical);
            cornerPresenter.Items.Should().ContainSingle().Which.Should().BeSameAs(host.Toasts[0]);
            host.Toasts[0].HasToastPosition.Should().BeFalse();
            host.Toasts[1].HasToastPosition.Should().BeTrue();
            var positionContainer = host.GetVisualDescendants().OfType<ContentPresenter>()
                .Should().ContainSingle(control => ReferenceEquals(control.Content, host.Toasts[1])).Which;
            positionContainer.TranslatePoint(default, host).Should().Be(point);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ToastStackPosition_MovesAllDefaultToastsAndPreservesSpacing()
    {
        // Arrange
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        window.Show();
        try
        {
            _ = session.Toasts.ShowAsync("First", duration: TimeSpan.FromMinutes(1));
            _ = session.Toasts.ShowAsync("Second", duration: TimeSpan.FromMinutes(1));
            var independentPosition = new Point(260, 100);
            _ = session.Toasts.ShowAtAsync(independentPosition, "Independent", duration: TimeSpan.FromMinutes(1));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            var first = FindContainer(0);
            var second = FindContainer(1);
            var original = first.TranslatePoint(default, host);

            // Act
            var origin = new Point(64, 48);
            host.ToastStackPosition = origin;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            // Assert
            FindContainer(0).Should().BeSameAs(first);
            first.TranslatePoint(default, host).Should().Be(origin);
            second.TranslatePoint(default, host).Should().Be(new Point(origin.X, origin.Y + first.Bounds.Height + 8));
            FindContainer(2).TranslatePoint(default, host).Should().Be(independentPosition);

            // Act
            host.PropertyChanged += RestoreCornerWhenTransformChanges;
            host.ToastStackPosition = new Point(72, 56);
            host.PropertyChanged -= RestoreCornerWhenTransformChanges;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            // Assert
            host.ToastStackPosition.Should().BeNull();
            first.TranslatePoint(default, host).Should().Be(original);
        }
        finally
        {
            window.Close();
        }

        ContentPresenter FindContainer(int index) => host.GetVisualDescendants().OfType<ContentPresenter>()
            .Should().ContainSingle(control => ReferenceEquals(control.Content, host.Toasts[index])).Which;

        void RestoreCornerWhenTransformChanges(object? sender, AvaloniaPropertyChangedEventArgs args)
        {
            if (args.Property == AppShellOverlayHost.ToastStackTransformProperty && args.NewValue is not null)
            {
                host.ToastStackPosition = null;
            }
        }
    }

    [AvaloniaFact]
    public async Task PositionedToastLayer_DoesNotInheritAnItemsControlBackground()
    {
        // Arrange
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Styles.Add(new Style(static selector => selector.OfType<ItemsControl>())
        {
            Setters = { new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent) }
        });
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        window.Show();
        try
        {
            // Act
            _ = session.Toasts.ShowAtAsync(new Point(50, 50), "Positioned", TimeSpan.FromMinutes(1));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            // Assert
            host.GetVisualDescendants().OfType<ItemsControl>()
                .Should().ContainSingle(control => control.Name == "PositionedToastPresenter").Which
                .Background.Should().BeNull();
        }
        finally
        {
            window.Close();
        }
    }

    private static ISolidColorBrush GetThemeSurface(Window window) =>
        Assert.IsAssignableFrom<ISolidColorBrush>(
            window.FindResource(window.ActualThemeVariant, "SystemControlBackgroundAltHighBrush"));
}
