namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.Views;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class HistoryLab : NavigationLab
{
    private int _creations;
    private int _visits;

    internal HistoryLab(RecipeId id)
    {
        switch (id)
        {
            case RecipeId.Selection:
                AddSection("files", Pick("Файлы", "Files"), Page(Pick("Файлы", "Files"),
                    ActionButton(Pick("Открыть папку", "Open folder"), ShowFolder, true)));
                Status.Text = Pick("Первое нажатие «Назад» снимет выделение, второе закроет папку.",
                    "Press Back once to clear the selection and again to close the folder.");
                break;
            case RecipeId.Double:
                AddSection("shop", Pick("Каталог", "Catalog"), Page(Pick("Каталог", "Catalog"),
                    Note(Pick("Кресло «Линия» · 12 900 ₽", "Linea armchair · ₽12,900")),
                    ActionButton(Pick("Двойное нажатие", "Double tap"), OpenTwiceAsync, true)));
                Status.Text = Pick("Два одновременных запроса к одному товару.",
                    "Two simultaneous requests for the same product.");
                break;
            case RecipeId.Telemetry:
                AddSection("catalog", Pick("Каталог", "Catalog"), Page(Pick("Каталог", "Catalog"),
                    ActionButton(Pick("Открыть товар", "Open product"), () =>
                        Open(Page(Pick("Кресло «Линия»", "Linea armchair"),
                            ActionButton(Pick("Характеристики", "Specifications"),
                                () => Open(Page(Pick("Характеристики", "Specifications"),
                                    Note(Pick("Дуб · 6 кг", "Oak · 6 kg")), Back()))),
                            Back())), true)));
                Status.Text = Pick("Записано переходов · 0", "Recorded visits · 0");
                Shell.AttachedToVisualTree += (_, _) => Subscribe();
                Shell.DetachedFromVisualTree += (_, _) => _subscription?.Dispose();
                break;
            default:
                ConfigureHistory(id == RecipeId.ForwardBranch);
                break;
        }
    }

    private Task ShowFolder()
    {
        var items = new ListBox
        {
            ItemsSource = new[]
                { Pick("Смета.xlsx", "Estimate.xlsx"), Pick("План.pdf", "Plan.pdf"), Pick("Фото.jpg", "Photo.jpg") },
            SelectionMode = SelectionMode.Multiple,
            SelectedIndex = 0
        };
        var folder = Page(Pick("Проект", "Project"), items, Back());
        AppShell.SetBackHandler(folder, new ClearSelectionCommand(items));
        return Open(folder);
    }

    private void ConfigureHistory(bool branch)
    {
        var target = ShellPageTarget<string>.Create<string>((_, context) => context.Input,
            title => Page(title, Note(Pick("Экземпляр статьи ·", "Article instance ·") + $" {++_creations}"), Back()));
        var forward = new Button { Content = Pick("Вперёд", "Forward"), Command = Shell.ForwardCommand };
        var contents = Page(Pick("Содержание", "Contents"),
            ActionButton(Pick("Открыть статью", "Open article"),
                () => Nav.PushAsync(target, Pick("Утро в горах", "Morning in the mountains")), true),
            ActionButton(Pick("Другая статья", "Another article"),
                () => Nav.PushAsync(target, Pick("Вечер у моря", "Evening by the sea"))), forward);
        Shell.Items.Add(new ShellSection
            { Id = "articles", Header = Pick("Журнал", "Journal"), Content = contents, ForwardLimit = 5 });
        Status.Text = branch
            ? Pick("Вернитесь назад и откройте другую статью. Прежняя ветка истории исчезнет.",
                "Go back and open another article. The old forward history will be cleared.")
            : Pick("Откройте статью и вернитесь назад. Кнопка «Вперёд» откроет её заново.",
                "Open an article and go back. Press Forward to open it again.");
    }

    private async Task OpenTwiceAsync()
    {
        _creations = 0;
        var request = new ShellPageRequest(async token =>
        {
            _creations++;
            await Task.Delay(500, token);
            return new ShellPageContent(Page(Pick("Кресло «Линия»", "Linea armchair"),
                Note(Pick("Товар № 42 · в наличии", "Product #42 · in stock")), Back()));
        }) { Options = PageOptions.JoinDuplicates("product-42") };

        Status.Text = Pick("Загружаем товар…", "Loading product…");
        await Task.WhenAll(Nav.PushAsync(request), Nav.PushAsync(request));
        Status.Text = Pick("Запросов · 2   Создано карточек ·", "Requests · 2   Cards created ·") + $" {_creations}";
    }

    private IAsyncEventSubscription? _subscription;

    private void Subscribe()
    {
        _subscription = Nav.NavigationEvents.Subscribe<PagePushed>(async (_, token) =>
        {
            await Task.Delay(500, token);
            await Dispatcher.UIThread.InvokeAsync(() =>
                Status.Text = Pick("Записано переходов ·", "Recorded visits ·") + $" {++_visits}");
        }, EventConcurrency.Sequential, EventExecution.Background, queueCapacity: 2);
    }
}
