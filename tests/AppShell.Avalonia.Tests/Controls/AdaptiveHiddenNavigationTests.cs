namespace AppShell.Avalonia.Tests.Controls;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Themes;

public sealed class AdaptiveHiddenNavigationTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HiddenNavigation_InitialWideLayoutAndResizes_KeepPageVisible(bool adaptive)
    {
        await using var session = new AppShellSession();
        var content = new TextBlock { Text = "Page content" };
        var page = new ContentPage { Content = content };
        AppShell.SetIsNavigationVisible(page, false);
        var section = new ShellSection { Id = "main", Header = "Main", Content = page, PageTransition = null };
        AppShell.SetIsNavigationVisible(section, false);
        var otherContent = new TextBlock { Text = "Other page" };
        var otherPage = new ContentPage { Content = otherContent };
        AppShell.SetIsNavigationVisible(otherPage, false);
        var other = new ShellSection { Id = "other", Header = "Other", Content = otherPage, PageTransition = null };
        AppShell.SetIsNavigationVisible(other, false);
        var shell = new AppShell
        {
            Session = session, Items = { section, other }, SelectedIndex = 0, PageTransition = null,
            IsAdaptive = adaptive
        };
        var host = new Grid();
        var window = new Window { Width = 990, Height = 600, Content = host };
        var theme = new ShellTheme();
        Application.Current!.Styles.Add(theme);
        var uri = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(uri) { Source = uri });
        try
        {
            window.Show();
            window.UpdateLayout();
            host.Children.Add(shell);
            var step = 0;
            foreach (var width in new[] { 990, 700, 990 })
            {
                window.Width = width;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                shell.IsNavigationEffectivelyVisible.Should().BeFalse();
                shell.SelectedSection.Should().BeSameAs(section);
                section.IsAttachedToVisualTree().Should()
                    .BeTrue("the page must remain visible at width {0}, step {1}", width, step++);
                page.IsAttachedToVisualTree().Should().BeTrue();
                content.IsAttachedToVisualTree().Should().BeTrue();
                content.IsEffectivelyVisible.Should().BeTrue();
                content.Bounds.Width.Should().BeGreaterThan(0);
                content.Bounds.Height.Should().BeGreaterThan(0);

                shell.SelectedIndex = 1;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                otherContent.IsAttachedToVisualTree().Should().BeTrue();
                otherContent.Bounds.Width.Should().BeGreaterThan(0);
                shell.SelectedIndex = 0;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                content.IsAttachedToVisualTree().Should().BeTrue();

                AppShell.SetIsNavigationVisible(page, true);
                AppShell.SetIsNavigationVisible(section, true);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                shell.IsNavigationEffectivelyVisible.Should().BeTrue();
                content.IsAttachedToVisualTree().Should().BeTrue();
                AppShell.SetIsNavigationVisible(page, false);
                AppShell.SetIsNavigationVisible(section, false);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                shell.IsNavigationEffectivelyVisible.Should().BeFalse();
                content.IsAttachedToVisualTree().Should().BeTrue();
            }
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }
}
