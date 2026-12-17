namespace AppShell.Avalonia.Clinic.ViewModels.Work;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;

internal static class OfficeLists
{
    private const string WorkHere = "Переключиться";
    private const string Here = "Текущая роль";
    private const string EmployeeFormat = "{0} · {1} · участок {2:00} · аккредитация до {3:dd.MM.yyyy}";
    private const string AwayFormat = "Замещает № {0}";
    private const string Present = "На смене";
    private const string DeliveryFormat = "Пакет № {0:0000} · демонстрационный канал";
    private const string Pending = "Отправить";
    private const string Retry = "Повторить";
    private const string Received = "Принято";
    private const string RetryPending = "Проверить ответ";
    private const string Denied = "Отказ";
    private const string Allowed = "Доступ";
    private const string AuditFormat = "№ {0:0000} · {1} · объект {2}";
    private const string Channels = "Переполнение очереди";
    private const string Count = "Пакетов пропущено из-за переполнения";
    private const string Demo = "Учебная сводка";
    private const string Registered = "Карт в реестре";
    private const string Documents = "Медицинских документов";
    private const string Encounters = "Протоколов приёма";
    private const string Decisions = "Решений комиссий";
    private const string Monitoring = "Наблюдение в текущей смене";
    private const string Due = "Осмотры на сегодня и просроченные";
    private const string Booked = "Записано сегодня";
    private const string Beds = "Занятые места дневного стационара";
    private const string Data = "Учебное хранилище";
    private const string Navigation = "AppShell";
    private const string Source = "Данные демонстрационного дня";
    private const string Dates = "Календарь наблюдения";
    private const string About = "О программе";

    private const string Instructions =
        "Выберите пациента и начните приём. Направьте к психологу, смените роль и откройте задачи.";

    private const string Steps =
        "Заключение появится в карте врача. Представьте материалы на комиссию, оформите решение и вернитесь к роли врача.";

    private const string Safety = "Только вымышленные сведения. Данные и черновики удалятся при закрытии приложения.";

    private const string Adapt =
        "Ctrl+K — поиск · Ctrl+S — сохранить · Alt+← — назад · Ctrl+L — блокировка · F4 — изнутри";

    private const string Legal = "Учебные правила";

    private const string Rule =
        "Закон 3185-1, ст. 9, 11, 23–27. Порядок № 453н. Решение комиссии и согласие на лечение учитываются отдельно.";

    private const string Calendar =
        "Учебный день 17.12.2026. Сроки считаются по пятидневной неделе 2026–2027 без региональных праздников.";

    private const string CountDiagnosis = "Карты с записями о диагнозе за смену";
    private const string Diagnosis = "Записей о диагнозе за смену";
    private const string GroupFormat = "Диспансерное наблюдение · Д-{0}";
    private const string NoGroup = "Группа ещё не определена";
    private const string Formats = "Формы 10 и 36";
    private const string Note = "Данные для подготовки отчётности. Официальная отчётность не формируется.";

    private static readonly string[] _channels =
        ["Региональная МИС", "РЭМД", "Федеральный регистр", "Лаборатория", "ОМС", "Рецепты", "Льготы", "ЕСИА"];

    public static IEnumerable<WorkRow> Build(MainViewModel desk, Module module)
    {
        var role = desk.Role;
        var store = desk.Store;
        switch (module)
        {
            case Module.Menu:
                foreach (var item in desk.Menu.Where(option => option.Module != Module.Menu))
                {
                    yield return new WorkRow(item.Text, desk.User.Name, Catalog.AppTitle, Intent.Section)
                        { Destination = item.Module };
                }

                break;
            case Module.Roles:
                foreach (var place in Workplace.All)
                {
                    yield return new WorkRow(place.Name, place.Clinician,
                        place.Role == role ? Here : WorkHere, Intent.Role) { Role = place.Role };
                }

                break;
            case Module.Team:
                foreach (var item in store.Team.List(role))
                {
                    yield return new WorkRow(item.Name, string.Format(EmployeeFormat, Workplace.For(item.Role).Name,
                            item.Unit, item.Area, item.Certificate),
                        item.Away ? string.Format(AwayFormat, item.Substitute) : Present,
                        role is Role.Chief or Role.Head ? Intent.Staff : Intent.Info) { Id = item.Id };
                }

                break;
            case Module.Sync:
                yield return new WorkRow(Channels, Count, store.Exchange.Dropped.ToString());
                foreach (var item in store.Exchange.Items(role))
                {
                    var state = item.Stage switch
                    {
                        Delivery.Pending => Pending, Delivery.Failed => Retry,
                        Delivery.Retry => RetryPending, _ => Received
                    };
                    yield return new WorkRow(_channels[(int)item.Channel], string.Format(DeliveryFormat, item.Id),
                        state,
                        item.Stage == Delivery.Accepted ? Intent.Info : Intent.Delivery) { Id = item.Id };
                }

                break;
            case Module.Audit:
                foreach (var item in store.Audit(role))
                {
                    yield return new WorkRow(item.Operation, string.Format(AuditFormat, item.Sequence,
                        Workplace.For(item.By).Name, item.Subject), item.Denied ? Denied : Allowed);
                }

                break;
            case Module.Metrics when store.Statistics(role) is { } info:
                yield return Metric(Registered, info.People, Module.People);
                yield return Metric(Encounters, info.Encounters);
                yield return Metric(Documents, info.Documents);
                yield return Metric(Decisions, info.Decisions);
                yield return Metric(Booked, info.Booked, Module.Desk);
                yield return Metric(Monitoring, info.Monitoring, Module.Observe);
                yield return Metric(Due, info.Due, Module.Observe);
                yield return Metric(Beds, info.Beds, Module.Ward);
                yield return new WorkRow(Formats, Note, Demo);
                yield return Metric(CountDiagnosis, info.NewDiagnoses);
                yield return Metric(Diagnosis, info.DiagnosisEntries);
                foreach (var group in Enum.GetValues<global::AppShell.Avalonia.Clinic.Records.Group>())
                {
                    var name = group == global::AppShell.Avalonia.Clinic.Records.Group.None
                        ? NoGroup
                        : string.Format(GroupFormat, (int)group);
                    yield return Metric(name, info.ObservedByGroup.GetValueOrDefault(group));
                }

                break;
            case Module.Help:
                yield return new WorkRow(About, Safety, Catalog.Demo);
                yield return new WorkRow(Catalog.DeskTitle, Instructions, "01");
                yield return new WorkRow(Catalog.BoardsTitle, Steps, "02");
                yield return new WorkRow(Legal, Rule, "03");
                yield return new WorkRow(Dates, Calendar, "04");
                yield return new WorkRow(Navigation, Adapt, "05");
                break;
        }

        WorkRow Metric(string title, int value, Module? destination = null)
        {
            var canOpen = destination.HasValue && WorkspaceAccess.Allows(role, destination.Value);
            return new WorkRow(title, canOpen ? Source : Data, value.ToString("N0", DemoCalendar.Culture),
                canOpen ? Intent.Section : Intent.Info) { Destination = destination ?? Module.Metrics };
        }
    }
}
