namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using Microsoft.Extensions.DependencyInjection;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class LinkLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var provider = new ServiceCollection()
            .AddScoped(static services => new AppShellSession
            {
                PageScopeFactory = services.GetRequiredService<IServiceScopeFactory>()
            })
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        var scope = provider.CreateAsyncScope();
        var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();
        var main = Section("home", Pick("Главная", "Home"), Pick("Выберите ссылку выше", "Choose a link above"));
        var shell = new AppShell
        {
            Session = session,
            HandleSystemBack = false,
            Items = { main },
            SelectedIndex = 0
        };
        if (id == RecipeId.UnknownLink)
        {
            shell.Items.Add(Section("reports", Pick("Отчёты", "Reports"), Pick("Продажи за ноябрь", "November sales")));
        }

        var lab = new LinkLab(session, id);
        var pane = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new AppShellOverlayHost
            {
                Session = session,
                ApplySafeAreaPadding = false,
                Content = new Grid
                {
                    RowDefinitions = new RowDefinitions("Auto,*"),
                    Children = { lab.Toolbar, shell }
                }
            }
        };
        Grid.SetRow(shell, 1);
        pane.DetachedFromVisualTree += async (_, _) =>
        {
            await scope.DisposeAsync();
            await provider.DisposeAsync();
        };
        return pane;
    }

    private static ShellSection Section(string id, string title, string description)
    {
        var page = new ContentPage { Content = Card(title, description) };
        NavigationPage.SetHasNavigationBar(page, false);
        AppShell.SetIsNavigationVisible(page, false);
        var section = new ShellSection { Id = id, Header = title, Content = page, PageTransition = null };
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(section, false);
        return section;
    }

    internal static Control Card(string title, string description) => new ScrollViewer
    {
        Content = new StackPanel
        {
            Spacing = 6,
            Margin = new Thickness(16),
            Children =
            {
                new TextBlock
                {
                    Text = title,
                    FontWeight = FontWeight.SemiBold,
                    FontSize = 19,
                    Foreground = Brush.Parse("#3730A3"),
                    TextWrapping = TextWrapping.Wrap
                },
                Label(description)
            }
        }
    };

    internal static TextBlock Label(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#475569")
    };
}
