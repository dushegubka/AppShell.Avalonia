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
                    Note(Pick("В папке «Проект» три файла. Один уже выбран.",
                        "The Project folder holds three files. One is already selected.")),
                    ActionButton(Pick("Открыть папку", "Open folder"), ShowFolder, true)));
                Status.Text = Pick("Первое нажатие «Назад» снимет выделение, второе закроет папку.",
                    "Press Back once to clear the selection and again to close the folder.");
                break;
            case RecipeId.Double:
                AddSection("shop", Pick("Каталог", "Catalog"), Page(Pick("Каталог", "Catalog"),
                    Note(Pick("Кресло «Линия» · 12 900 ₽", "Linea armchair · ₽12,900")),
                    ActionButton(Pick("Двойное нажатие", "Double tap"), OpenTwiceAsync, true)));
                Status.Text = Pick("Нажмите один раз для двух запросов. Сравните число запросов и карточек.",
                    "Press once to send two requests. Check how many product cards open.");
                break;
            case RecipeId.Telemetry:
                AddSection("catalog", Pick("Каталог", "Catalog"), Page(Pick("Каталог", "Catalog"),
                    Note(Pick("Откройте товар и его характеристики. Счётчик обновится после каждого перехода.",
                        "Open the product and its specifications. Each visit updates the counter after a short delay.")),
                    ActionButton(Pick("Открыть товар", "Open product"), () =>
                        Open(Page(Pick("Кресло «Линия»", "Linea armchair"),
                            Note(Pick("Обработка идёт в фоне. Можно сразу перейти к характеристикам.",
                                "Tracking runs in the background. You can open the specifications immediately.")),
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
        var selected = Note("");

        void UpdateSelection() => selected.Text = items.SelectedIndex < 0
            ? Pick("Выделение снято. Нажмите «Назад», чтобы закрыть папку.",
                "Selection cleared. Press Back to close the folder.")
            : Pick("Выбрано файлов · ", "Selected files · ") + items.SelectedItems?.Count;

        items.SelectionChanged += (_, _) => UpdateSelection();
        UpdateSelection();
        var folder = Page(Pick("Проект", "Project"), selected, items, Back());
        AppShell.SetBackHandler(folder, new ClearSelectionCommand(items));
        return Open(folder);
    }

    private void ConfigureHistory(bool branch)
    {
        var target = ShellPageTarget<string>.Create<string>((_, context) => context.Input,
            title => Page(title, Note(title == Pick("Утро в горах", "Morning in the mountains")
                    ? Pick("На рассвете туман поднялся над перевалом.", "At dawn, the mist rose above the pass.")
                    : Pick("У причала зажглись первые огни.", "The first lights came on by the pier.")),
                Note(Pick("Экземпляр статьи ·", "Article instance ·") + $" {++_creations}"), Back()));
        var forward = new Button { Content = Pick("Вперёд", "Forward"), Command = Shell.ForwardCommand };
        var contents = Page(Pick("Содержание", "Contents"),
            Note(branch
                ? Pick("Сначала откройте «Утро в горах». После возврата выберите «Другая статья».",
                    "Open Morning in the mountains, go back and choose Another article.")
                : Pick("Откройте статью и нажмите «Назад». Кнопка «Вперёд» станет доступна.",
                    "Open an article and press Back to enable Forward.")),
            ActionButton(Pick("Открыть статью", "Open article"),
                () => Nav.PushAsync(target, Pick("Утро в горах", "Morning in the mountains")), true),
            ActionButton(Pick("Другая статья", "Another article"),
                () => Nav.PushAsync(target, Pick("Вечер у моря", "Evening by the sea"))), forward);
        Shell.Items.Add(new ShellSection
        {
            Id = "articles", Header = Pick("Журнал", "Journal"), Content = contents, PageTransition = null,
            ForwardLimit = 5
        });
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
