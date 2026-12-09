namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class OverlayThemeTests
{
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
        var fluent = new FluentTheme();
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

        application.Styles.Add(fluent);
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

            var light = overrideTheme ? Brushes.Linen : GetFluentSurface(window);
            Assert.Equal(light.Color, Assert.IsAssignableFrom<ISolidColorBrush>(surface.Background).Color);
            Assert.Equal(new Thickness(overrideTheme ? 30 : 16), presenter.Margin);
            Assert.Equal(new Thickness(overrideTheme ? 24 : 12), toastList.Margin);
            Assert.Equal(overrideTheme ? 20d : 8d, Assert.IsType<StackPanel>(toastList.ItemsPanelRoot).Spacing);

            window.RequestedThemeVariant = ThemeVariant.Dark;
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            var dark = overrideTheme ? Brushes.Navy : GetFluentSurface(window);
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
            application.Styles.Remove(fluent);
        }
    }

    private static ISolidColorBrush GetFluentSurface(Window window) =>
        Assert.IsAssignableFrom<ISolidColorBrush>(
            window.FindResource(window.ActualThemeVariant, "SystemControlBackgroundAltHighBrush"));
}
