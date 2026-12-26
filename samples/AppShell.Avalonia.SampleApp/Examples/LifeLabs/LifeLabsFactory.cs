namespace AppShell.Avalonia.SampleApp.Examples.LifeLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class LifeLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var session = new AppShellSession();
        var lifecycle = new ShellLifecycle();
        var demo = new LifeDemo(lifecycle);
        demo.Configure(id, session);

        var main = Section("main", Pick("Экран", "Screen"), demo.Body, lifecycle);
        var report = Section("report", Pick("Отчёт", "Report"), new StackPanel
        {
            Spacing = 12,
            Children =
            {
                LifeDemo.Label(Pick("Экран скрыт", "Screen hidden"), 20),
                LifeDemo.Label(Pick("Вернитесь на экран и сравните счётчики запусков.",
                    "Return to the screen and compare the run counts."))
            }
        });
        var shell = new AppShell { IsAdaptive = false, Session = session, Items = { main, report }, SelectedIndex = 0 };
        var host = new AppShellOverlayHost
        {
            Session = session,
            Content = shell,
            ApplySafeAreaPadding = false
        };
        host.Resources["AppShell.Overlay.ConfirmLabel"] = Pick("Подтвердить", "Confirm");
        host.Resources["AppShell.Overlay.CancelLabel"] = Pick("Отмена", "Cancel");
        var switchPage = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        switchPage.Classes.Add("primary");
        var state = LifeDemo.Label("");

        void Update()
        {
            switchPage.IsHitTestVisible = !lifecycle.State.HasModalOverlay;
            switchPage.Focusable = !lifecycle.State.HasModalOverlay;
            switchPage.Content = lifecycle.IsCurrent
                ? Pick("Перейти к отчёту", "Open report")
                : Pick("Вернуться", "Return");
            state.Text = lifecycle.State.HasModalOverlay
                ? Pick("Открыт диалог", "Dialog open")
                : lifecycle.IsActive
                    ? Pick("Экран активен", "Screen active")
                    : Pick("Экран скрыт", "Screen hidden");
        }

        lifecycle.PropertyChanged += (_, _) => Update();
        Update();
        switchPage.Click += async (_, _) =>
        {
            switchPage.IsEnabled = false;
            try
            {
                var target = lifecycle.IsCurrent ? "report" : "main";
                await session.Navigation.SelectSectionAsync(new ShellSectionId(target));
            }
            finally
            {
                switchPage.IsEnabled = true;
            }
        };

        var footer = new StackPanel
        {
            Margin = new Thickness(16, 8, 16, 16),
            Spacing = 8,
            Children = { state, demo.Metrics, switchPage }
        };
        Grid.SetRow(footer, 1);
        var frame = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Children = { host, footer } }
        };
        frame.DetachedFromVisualTree += async (_, _) => await session.DisposeAsync();
        return frame;
    }

    private static ShellSection Section(string id, string header, StackPanel body, ShellLifecycle? lifecycle = null)
    {
        body.Margin = new Thickness(16);
        var page = new ContentPage { Content = new ScrollViewer { Content = body } };
        AppShell.SetLifecycle(page, lifecycle);
        var section = new ShellSection { Id = id, Header = header, Content = page, PageTransition = null };
        NavigationPage.SetHasNavigationBar(page, false);
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(page, false);
        AppShell.SetIsNavigationVisible(section, false);
        return section;
    }
}
