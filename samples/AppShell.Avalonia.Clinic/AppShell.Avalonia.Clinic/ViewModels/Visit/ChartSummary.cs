namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Records;

public sealed class ChartSummary
{
    private const string ObserveFormat = "Диспансерное наблюдение  ·  Д-{0}";
    private const string Waiting = "Ожидает выбора группы";
    private const string Consult = "Консультативная помощь";
    private const string Agreement = "Согласие оформлено";
    private const string Refusal = "Отказ зарегистрирован";
    private const string Check = "Проверьте согласие";
    private const string Report = "Заключение готово";
    private const string Referred = "У психолога";
    private const string Board = "На комиссии";
    private const string Correction = "На доработке";
    private const string Alert = "Информировать до {0:dd.MM}";
    private const string FollowUp = "Осмотр до {0:dd.MM}";
    private const string Review = "Контроль до {0:dd.MM}";
    private const string Office = "Регистрация";

    public ChartSummary(CaseFile? file)
    {
        var purpose = file?.Group ?? Group.None;
        Care = file is null
            ? Office
            : file.Observed
                ? purpose == Group.None ? Waiting : string.Format(ObserveFormat, (int)purpose)
                : Consult;
        Consent = file is null ? "" : file.Consented ? Agreement : file.Refused ? Refusal : Check;
        Agreed = file?.Consented == true;
        Stage = file switch
        {
            { NoticeDue: { } due } => string.Format(Alert, due),
            { ReviewDue: { } due } => string.Format(Review, due),
            { Commission: CommissionStatus.Pending } => Board,
            { Commission: CommissionStatus.Returned } => Correction,
            { NextVisit: { } due } => string.Format(FollowUp, due),
            { AwaitingReport: true } => Referred,
            { HasAssessment: true } => Report,
            _ => ""
        };
    }

    public string Care { get; }
    public string Consent { get; }
    public string Stage { get; }
    public bool Agreed { get; }
    public bool HasStage => Stage.Length != 0;
}
