namespace AppShell.Avalonia.Clinic.ViewModels.Work;

using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

public static class Catalog
{
    public const string UpdateReceived = "Поступили изменения · проверьте задачи";
    public const string MenuTitle = "Все разделы";
    public const string AppTitle = "Клиника";
    public const string Demo = "ДЕМО";
    public const string Card = "Карта";
    public const string Protocol = "Приём";
    public const string Later = "Отложить";
    public const string Close = "Закрыть";
    public const string Queue = "Очередь";
    public const string Saved = "Черновик сохранён";
    public const string FirstLine = "Демонстрационные данные · без отправки в медицинские системы";
    public const string Unknown = "—";
    public const string Today = "Сегодня";
    public const string Scheduled = "Записан";
    public const string Waiting = "Ожидает";
    public const string InVisit = "На приёме";
    public const string Completed = "Завершён";
    public const string Absent = "Неявка";
    public const string Timetable = "Расписание";
    public const string AddPerson = "Новый пациент";
    public const string NoMatches = "Нет подходящих записей";
    public const string Booking = "Записать";
    public const string RoleWindow = "Открыть в новом окне";
    public const string Simulated = "Демо-подпись";
    public const string Blocked = "Экран заблокирован";
    public const string StaleDraft = "Протокол изменён в другом окне. Проверьте историю приёма.";
    public const string DraftIncomplete = "Заполните наблюдения и заключение";
    public const string Exported = "Учебная копия сохранена";
    public const string Error = "Не удалось выполнить действие. Повторите попытку.";
    public const string Restricted = "Клинические записи скрыты для этой роли";

    public const string DeskTitle = "Мой день";
    public const string PeopleTitle = "Пациенты";
    public const string InboxTitle = "Задачи";
    public const string ActionsTitle = "Действия";
    public const string ObserveTitle = "Наблюдение";
    public const string BoardsTitle = "Комиссии";
    public const string VisitsTitle = "Вызовы";
    public const string WardTitle = "Стационар";
    public const string PharmacyTitle = "Назначения";
    public const string LawTitle = "Право";
    public const string PapersTitle = "Документы";
    public const string TeamTitle = "Персонал";
    public const string MetricsTitle = "Статистика";
    public const string SyncTitle = "Обмен";
    public const string AuditTitle = "Аудит";
    public const string InsideTitle = "Изнутри";
    public const string RolesTitle = "Рабочее место";
    public const string HelpTitle = "Памятка";
    private const string DoneMessage = "Сохранено в демо";
    private const string MissingMessage = "Действие больше недоступно";
    private const string ForbiddenMessage = "У рабочего места нет доступа";
    private const string RequiredMessage = "Заполните обязательные поля и подтвердите основание";
    private const string SequenceMessage = "Сначала завершите предыдущий этап";
    private const string StaleMessage = "Карта изменилась в другом окне. Проверьте новую версию";
    private const string ConsentMessage = "Проверьте основание для вмешательства и согласие";
    private const string RepresentativeMessage = "Проверьте полномочия представителя";
    private const string OccupiedMessage = "Время или место уже занято";
    private const string InvalidDateMessage = "Выберите рабочий день и время с 08:00 до 19:00";
    private const string DuplicateMessage = "Такая карточка уже есть";
    private const string ConflictMessage = "Проверьте замещение сотрудника";
    private const string CapacityMessage = "Ресурс исчерпан";

    public static string Text(this Module module) => module switch
    {
        Module.Menu => MenuTitle,
        Module.Desk => DeskTitle,
        Module.People => PeopleTitle,
        Module.Inbox => InboxTitle,
        Module.Actions => ActionsTitle,
        Module.Observe => ObserveTitle,
        Module.Boards => BoardsTitle,
        Module.Visits => VisitsTitle,
        Module.Ward => WardTitle,
        Module.Pharmacy => PharmacyTitle,
        Module.Law => LawTitle,
        Module.Papers => PapersTitle,
        Module.Team => TeamTitle,
        Module.Metrics => MetricsTitle,
        Module.Sync => SyncTitle,
        Module.Audit => AuditTitle,
        Module.Inside => InsideTitle,
        Module.Roles => RolesTitle,
        Module.Help => HelpTitle,
        _ => Unknown
    };

    public static string Explain(this Status status) => status switch
    {
        Status.Done => DoneMessage,
        Status.Missing => MissingMessage,
        Status.Forbidden => ForbiddenMessage,
        Status.Required => RequiredMessage,
        Status.Sequence => SequenceMessage,
        Status.Stale => StaleMessage,
        Status.Consent => ConsentMessage,
        Status.Representative => RepresentativeMessage,
        Status.Occupied => OccupiedMessage,
        Status.InvalidDate => InvalidDateMessage,
        Status.Duplicate => DuplicateMessage,
        Status.Conflict => ConflictMessage,
        Status.Capacity => CapacityMessage,
        _ => Unknown
    };

    public static string Badge(this Attendance state) => state switch
    {
        Attendance.Complete => Completed,
        Attendance.Waiting => Waiting,
        Attendance.InProgress => InVisit,
        Attendance.Missed => Absent,
        Attendance.Booked => Scheduled,
        _ => Unknown
    };
}
