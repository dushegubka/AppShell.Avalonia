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
        var main = StartPage(id);
        var shell = new AppShell
        {
            Session = session,
            HandleSystemBack = false,
            IsAdaptive = false,
            PageTransition = null,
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
                    Children = { new ScrollViewer { MaxHeight = 280, Content = lab.Toolbar }, shell }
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

    private static ShellSection StartPage(RecipeId id)
    {
        var (title, description) = id switch
        {
            RecipeId.Route => (Pick("Карточка товара", "Product details"),
                Pick(
                    "Нажмите «Открыть», затем попробуйте заменить 42 на abc. Проверьте, как обработчик принимает число.",
                    "Click Open, then replace 42 with abc and open again. Check how the route handles a number.")),
            RecipeId.FormLink => (Pick("Адрес из ссылки", "Address from a link"),
                Pick("Нажмите «Открыть», исправьте адрес и сохраните. Откройте второй адрес и отмените изменения.",
                    "Click Open, edit the address and save it. Open the second address and cancel your changes.")),
            RecipeId.NestedUrl => (Pick("Задача в проекте", "Project task"),
                Pick("Откройте задачу № 42 в двух проектах. Нажмите «Назад», чтобы сравнить номера проектов.",
                    "Open task #42 in both projects. Click Back to compare project IDs.")),
            RecipeId.UnknownLink => (Pick("Переход по старой ссылке", "An old bookmark"),
                Pick("Нажмите «Открыть» и выберите, перейти ли к отчётам. Сравните с отказом для /reports/13.",
                    "Click Open and choose whether to go to reports. Compare that with denied access to /reports/13.")),
            RecipeId.RedirectLoop => (Pick("Проверка перенаправлений", "Redirect checks"),
                Pick("Нажмите «Открыть», затем разрешите /login и повторите. Сравните число проверок.",
                    "Click Open, then allow /login and open again. Compare the number of checks.")),
            RecipeId.ShareUri => (Pick("Ссылка на заказ", "Order link"),
                Pick("Измените вкладку и нажмите «Открыть». Очистите поле вкладки и откройте ссылку ещё раз.",
                    "Edit the tab and click Open. Clear the tab field and open the new link again.")),
            RecipeId.MultiFilter => (Pick("Фильтры каталога", "Catalog filters"),
                Pick("Нажмите «Открыть», затем выберите пример с одной меткой и откройте его. Сравните метки.",
                    "Click Open, then select and open the single-tag example. Compare the tags.")),
            RecipeId.LinkPreview => (Pick("Проверка без перехода", "Preview without navigation"),
                Pick("Выберите обе ссылки по очереди. Нажмите «Открыть» для заказа и проверьте счётчик Intercept.",
                    "Select each link in turn. Click Open for the order and check the Intercept counter.")),
            RecipeId.ColdLink => (Pick("Входящие ссылки", "Incoming links"),
                Pick(
                    "Дважды нажмите «Передать URI», затем «Запустить». После восстановления откроется последний заказ.",
                    "Click Receive URI twice, then Start. The last order opens after state restoration.")),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        return Section("home", Pick("Как проверить", "Instructions"), $"{title} · {description}");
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
