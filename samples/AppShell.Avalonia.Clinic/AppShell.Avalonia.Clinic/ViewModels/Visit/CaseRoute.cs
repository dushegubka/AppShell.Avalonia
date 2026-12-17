namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

public sealed class CaseRoute
{
    private const string Start = "Запросить обследование";
    private const string Assessment = "Открыть задачи психолога";
    private const string Board = "Открыть повестку комиссии";
    private const string Revision = "Дополнить материалы";
    private const string Ready = "Заключение в карте";
    private const string Decision = "Решение принято";
    private const string Details = "Все действия";
    private const string Referral = "Направление";
    private const string AssessmentState = "Обследование";
    private const string Meeting = "Комиссия";
    private const string FollowUp = "Наблюдение";
    private const string Visit = "Приём";
    private const string Authorization = "Проверка оснований";

    public CaseRoute(CaseFile? file)
    {
        if (file is null)
        {
            return;
        }

        if (file.Commission == CommissionStatus.Pending)
        {
            (Stage, Text, Assignee, Progress) = (Meeting, Board, Role.Commission, 71);
        }
        else if (file.Observed)
        {
            Stage = FollowUp;
            Action = file.Group == Group.None ? Step.Classify : file.NoticeDue.HasValue ? Step.Notice : Step.FollowUp;
            Text = Procedure.For(Action.Value).Label;
            Progress = file.NoticeDue.HasValue ? 84 : 100;
        }
        else if (file.Commission == CommissionStatus.Returned)
        {
            (Stage, Text, Action, Progress) = (Meeting, Revision, Step.SubmitBoard, 60);
        }
        else if (file.Commission == CommissionStatus.Decided)
        {
            (Stage, Text, Progress) = (Decision, Details, 100);
        }
        else if (file.AwaitingReport)
        {
            (Stage, Text, Assignee, Progress) = (AssessmentState, Assessment, Role.Psychologist, 40);
        }
        else if (!file.Consented)
        {
            Action = file.Person.Age < 15 ? Step.Representative : Step.Consent;
            (Stage, Text, Progress) = (Authorization, Procedure.For(Action.Value).Label, 5);
        }
        else if (file.HasAssessment)
        {
            (Stage, Action, Progress) = (Ready, Step.SubmitBoard, 54);
            Text = Procedure.For(Step.SubmitBoard).Label;
        }
        else
        {
            (Stage, Text, Action, Progress) = (Referral, Start, Step.Refer, 16);
        }
    }

    public string Stage { get; } = Visit;
    public string Text { get; } = Details;
    public Role? Assignee { get; }
    public Step? Action { get; }
    public int Progress { get; }
}
