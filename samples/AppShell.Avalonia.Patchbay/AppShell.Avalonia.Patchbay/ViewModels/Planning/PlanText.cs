namespace AppShell.Avalonia.Patchbay.ViewModels.Planning;

using global::AppShell.Avalonia.Patchbay.Planning;

public static class PlanText
{
    public const string Start = "Выберите свободный порт";
    public const string Target = "Выберите второй порт";
    public const string Inspect = "Выберите порт или линию";
    public const string Preview = "Просмотр шага · для правок вернитесь к плану";
    public const string Committed = "План применён в демо";
    public const string Linked = "Подключение добавлено в план";
    public const string Disconnected = "Отключение добавлено в план";
    public const string Unfinished = "Завершите или отмените отложенные подключения";
    public const string Empty = "Нет запланированных изменений";
    public const string Undo = "Последний шаг отменён";
    public const string Dropped = "Черновик удалён";
    public const string Parked = "Подключение отложено";
    private const string Occupied = "Порт занят · выберите другой";
    private const string Loop = "Выберите другой конец линии";
    private const string Reserved = "Порт уже используется в черновике";
    private const string Changed = "План изменён в другом окне · проверьте его снова";
    private const string Capacity = "Сначала примените или сократите план";
    private const string Missing = "Операция уже недоступна";
    private const string LinkFormat = "Подключить   {0} → {1}";
    private const string MoveFormat = "Перенести   {0} → {1}";
    private const string CutFormat = "Отключить   {0} ↔ {1}";

    public static string Describe(PatchStep step)
    {
        if (step.After is not { } after)
        {
            return string.Format(CutFormat, step.Before!.A, step.Before.B);
        }

        return step.Before is { } original
            ? string.Format(MoveFormat, original.Other(after.A), after.B)
            : string.Format(LinkFormat, after.A, after.B);
    }

    public static string Explain(Outcome outcome) => outcome switch
    {
        Outcome.Occupied => Occupied,
        Outcome.Loop => Loop,
        Outcome.Reserved => Reserved,
        Outcome.Changed => Changed,
        Outcome.Capacity => Capacity,
        Outcome.Unfinished => Unfinished,
        _ => Missing
    };
}
