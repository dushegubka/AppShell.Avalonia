namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;

public sealed class Procedure
{
    private readonly Role[] _roles;

    public Procedure(Step step, ActivityType category, string label, string prompt, params Role[] roles)
    {
        Step = step;
        Category = category;
        Label = label;
        Prompt = prompt;
        _roles = roles;
    }

    public Step Step { get; }
    public ActivityType Category { get; }
    public string Label { get; }
    public string Prompt { get; }
    public bool Permits(Role role) => _roles.Contains(role);

    public static Procedure For(Step step) => All[(int)step];

    public static IReadOnlyList<Procedure> All { get; } =
    [
        new(Step.Book, ActivityType.Intake, "Запись на приём", "Время и вид посещения", Role.Registrar),
        new(Step.Reschedule, ActivityType.Intake, "Перенос записи", "Причина переноса", Role.Registrar),
        new(Step.Cancel, ActivityType.Intake, "Отмена записи", "Основание отмены", Role.Registrar),
        new(Step.Arrive, ActivityType.Intake, "Прибытие пациента", "Сверка личности", Role.Registrar, Role.Nurse),
        new(Step.Miss, ActivityType.Intake, "Неявка", "Причина и принятые меры", Role.Registrar, Role.Nurse),
        new(Step.Transfer, ActivityType.Intake, "Смена участка", "Основание перевода", Role.Head),
        new(Step.Consent, ActivityType.Permission, "Согласие пациента", "Информация о вмешательстве и выборе пациента",
            Role.Psychiatrist, Role.Child),
        new(Step.Representative, ActivityType.Permission, "Согласие представителя", "Полномочия и реквизиты документа",
            Role.Child, Role.Psychiatrist),
        new(Step.Refuse, ActivityType.Permission, "Отказ от лечения", "Объём отказа и разъяснённые последствия",
            Role.Psychiatrist, Role.Child),
        new(Step.Visit, ActivityType.Visits, "Протокол приёма", "Запись врача", Role.Psychiatrist, Role.Child),
        new(Step.Refer, ActivityType.Referrals, "Направление к психологу", "Цель обследования", Role.Psychiatrist,
            Role.Child),
        new(Step.Assess, ActivityType.Reports, "Заключение психолога", "Результаты обследования", Role.Psychologist),
        new(Step.Rehab, ActivityType.Referrals, "План реабилитации", "Цели и участники программы", Role.Psychiatrist,
            Role.Child),
        new(Step.Therapy, ActivityType.Reports, "Сеанс психотерапии", "Посещение и динамика", Role.Therapist),
        new(Step.Support, ActivityType.Reports, "Социальное сопровождение", "План действий и результат", Role.Social),
        new(Step.SubmitBoard, ActivityType.Board, "Направление на комиссию", "Обоснование и материалы к рассмотрению",
            Role.Psychiatrist, Role.Child),
        new(Step.Revise, ActivityType.Board, "Возврат на доработку", "Каких данных не хватает", Role.Commission),
        new(Step.Establish, ActivityType.Board, "Установление наблюдения", "Состав комиссии и мотивированное решение",
            Role.Commission),
        new(Step.Decline, ActivityType.Board, "Отказ в установлении", "Мотивированное решение комиссии",
            Role.Commission),
        new(Step.Continue, ActivityType.Board, "Продолжение наблюдения", "Мотивированное решение комиссии",
            Role.Commission),
        new(Step.Stop, ActivityType.Board, "Прекращение наблюдения", "Состав комиссии и мотивированное решение",
            Role.Commission),
        new(Step.Classify, ActivityType.Monitoring, "Группа наблюдения", "Основание выбора или изменения группы",
            Role.Psychiatrist, Role.Child),
        new(Step.Notice, ActivityType.Monitoring, "Информирование", "Получатель и способ информирования",
            Role.Psychiatrist, Role.Child),
        new(Step.FollowUp, ActivityType.Monitoring, "Диспансерный приём", "Результаты осмотра, динамика и мероприятия",
            Role.Psychiatrist, Role.Child),
        new(Step.Outreach, ActivityType.Monitoring, "Вызов на дом", "Цель визита на дом", Role.Psychiatrist, Role.Nurse,
            Role.Child),
        new(Step.Home, ActivityType.Monitoring, "Домашний визит", "Результат выезда", Role.Psychiatrist, Role.Nurse,
            Role.Child),
        new(Step.Prescribe, ActivityType.Orders, "Лист назначения", "Демонстрационное назначение", Role.Psychiatrist,
            Role.Child),
        new(Step.Dispense, ActivityType.Orders, "Отметка об исполнении", "Исполнено по листу назначения", Role.Nurse),
        new(Step.Reaction, ActivityType.Orders, "Нежелательная реакция", "Описание и дата выявления", Role.Psychiatrist,
            Role.Child, Role.Nurse),
        new(Step.Referral, ActivityType.Hospital, "В дневной стационар", "Цель направления", Role.Psychiatrist,
            Role.Child),
        new(Step.Admit, ActivityType.Hospital, "Поступление", "Сверка направления и места", Role.Psychiatrist,
            Role.Child),
        new(Step.Rounds, ActivityType.Hospital, "Дневник стационара", "Наблюдения за день и процедуры",
            Role.Psychiatrist, Role.Child, Role.Nurse),
        new(Step.Discharge, ActivityType.Hospital, "Выписной эпикриз", "Итоги и рекомендации", Role.Psychiatrist,
            Role.Child),
        new(Step.Application, ActivityType.Legal, "Заявление об освидетельствовании",
            "Форма обращения, заявитель и обстоятельства", Role.Psychiatrist, Role.Child),
        new(Step.Court, ActivityType.Legal, "Судебный акт", "Реквизиты, предмет и дата решения", Role.Psychiatrist,
            Role.Child, Role.Head),
        new(Step.Review, ActivityType.Legal, "Заключение психиатра", "Основания, решение и документы",
            Role.Psychiatrist, Role.Child),
        new(Step.Hospital, ActivityType.Legal, "Сведения о госпитализации", "Основание и документы стационара",
            Role.Psychiatrist, Role.Child, Role.Head),
        new(Step.Mandate, ActivityType.Legal, "Назначенная судом мера", "Сведения из судебного акта", Role.Head),
        new(Step.Appeal, ActivityType.Legal, "Регистрация жалобы", "Предмет жалобы и получатель", Role.Head),
        new(Step.RequestCopy, ActivityType.Archive, "Запрос выписки", "Заявитель и подтверждение полномочий",
            Role.Registrar, Role.Archivist),
        new(Step.ReleaseCopy, ActivityType.Archive, "Выдача выписки", "Основание, объём, получатель и способ выдачи",
            Role.Archivist),
        new(Step.Amend, ActivityType.Documents, "Дополнение к документу", "Причина исправления и текст дополнения",
            Role.Psychiatrist, Role.Child, Role.Psychologist, Role.Therapist, Role.Social, Role.Nurse, Role.Head,
            Role.Commission),
        new(Step.Epicrisis, ActivityType.Documents, "Получение эпикриза", "Реквизиты выписки и основание рассмотрения",
            Role.Psychiatrist, Role.Child),
        new(Step.Diagnose, ActivityType.Documents, "Запись о диагнозе", "Код МКБ и заключение врача", Role.Psychiatrist,
            Role.Child),
        new(Step.Supply, ActivityType.Orders, "Приход на склад", "Партия и приходный документ", Role.Nurse),
        new(Step.Waitlist, ActivityType.Intake, "Лист ожидания", "Пожелания по времени", Role.Registrar)
    ];
}
