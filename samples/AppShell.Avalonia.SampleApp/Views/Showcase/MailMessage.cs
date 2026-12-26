namespace AppShell.Avalonia.SampleApp.Views.Showcase;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed record MailMessage(string Sender, string Subject, string Time, string Body, bool HasPlan = false)
{
    internal List<string> Replies { get; } = [];

    public string FirstName => Sender.Split(' ')[0];

    public static MailMessage[] CreateInbox() =>
    [
        new(Pick("Анна Волкова", "Anna Volkova"), Pick("Планы на неделю", "Plans for the week"), "10:24",
            Pick("Привет!\nОтправляю план работ на неделю.", "Hello!\nHere is our work plan for the week."), true),
        new(Pick("Максим Орлов", "Max Orlov"), Pick("Встреча по проекту", "Project meeting"), "09:47",
            Pick("Обсудим на созвоне завтра в 11:00?\nХочу показать новый прототип и договориться о сроках.",
                "Can we discuss this tomorrow at 11?\nI’d like to show you a new prototype and agree on a timeline.")),
        new(Pick("Ольга Соколова", "Olga Sokolova"), Pick("Отчёт за месяц", "Monthly report"),
            Pick("Вчера", "Yesterday"),
            Pick("Готова финальная версия отчёта.\nДобавила результаты последней недели и прогноз на декабрь.",
                "The final report is ready.\nI added last week’s results and the forecast for December.")),
        new(Pick("Илья Миронов", "Ilya Mironov"), Pick("Обновление приложения", "App update"),
            Pick("Вчера", "Yesterday"),
            Pick("Вышла новая сборка, проверь, пожалуйста, как работает поиск по письмам.",
                "The latest build is ready. Could you try the new email search?"))
    ];
}
