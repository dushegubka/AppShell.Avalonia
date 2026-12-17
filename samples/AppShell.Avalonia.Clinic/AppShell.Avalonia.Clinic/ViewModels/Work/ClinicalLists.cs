namespace AppShell.Avalonia.Clinic.ViewModels.Work;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

internal static class ClinicalLists
{
    private const string PersonFormat = "{0}  ·  {1}  ·  {2}";
    private const string WardFormat = "Место {0:00}";
    private const string UnitFormat = "На складе  ·  {0} ед.";
    private const string Stock = "Учебный препарат А";
    private const string Responsible = "Назначено рабочему месту";
    private const string Observed = "Под наблюдением";
    private const string Submit = "Рассмотрение комиссией";
    private const string Waiting = "Ожидает места";
    private const string Monitoring = "Следующий осмотр {0:dd.MM.yyyy}";
    private const string Inform = "Информировать до {0:dd.MM.yyyy}";
    private const string DateHint = "Контроль до {0:dd.MM.yyyy}";
    private const string NeedsGroup = "Назначить группу";
    private const string Order = "Ожидает исполнения";
    private const string OpenStock = "Приход";
    private const string Travel = "Запланирован выезд";
    private const string GroupFormat = "Д-{0}";
    private const string Area = "Участок 04";
    private const string Legal = "Учёт процедуры · проверьте полномочия и документ";
    private const string Decision = "Комиссия врачей-психиатров · мотивированное решение";
    private const string SignedFormat = "{0}  ·  {1}  ·  {2}";
    private const string CardFormat = "Карточка {0}";

    public static IEnumerable<WorkRow> People(IEnumerable<Patient> data) =>
        data.Select(person => new WorkRow(person.Name, string.Format(PersonFormat, person.BirthLabel, person.AreaLabel,
            person.Policy), person.Card, Intent.Patient) { Id = person.Id });

    public static IEnumerable<WorkRow> Build(MainViewModel desk, Module module)
    {
        var role = desk.Role;
        var store = desk.Store;
        if (module == Module.People)
        {
            yield break;
        }

        if (module == Module.Inbox)
        {
            foreach (var job in desk.Jobs)
            {
                if (store.Identify(role, job.PatientId) is not { } person)
                {
                    continue;
                }

                var caption = job.Action == Step.SubmitBoard && role == Role.Commission ? Submit : job.Label;
                yield return new WorkRow(caption,
                    string.Format(PersonFormat, person.ShortName, person.Card, Responsible),
                    job.Due.ToString("dd.MM.yyyy"), Intent.Patient) { Id = person.Id };
            }

            yield break;
        }

        if (module is Module.Actions or Module.Law || module == Module.Papers && role == Role.Archivist)
        {
            foreach (var spec in store.Available(role, desk.PatientId))
            {
                if (spec.Step is Step.Visit or Step.Amend ||
                    module == Module.Law && spec.Category != ActivityType.Legal)
                {
                    continue;
                }

                var description = spec.Category switch
                {
                    ActivityType.Legal => Legal,
                    ActivityType.Board when role == Role.Commission => Decision,
                    _ => spec.Prompt
                };
                yield return new WorkRow(spec.Label, description, desk.Person?.Card ?? Area, Intent.Action)
                    { Step = spec.Step, Id = desk.PatientId };
            }

            yield break;
        }

        if (module == Module.Papers)
        {
            foreach (var doc in store.History(role, desk.PatientId))
            {
                yield return new WorkRow(doc.Label, string.Format(SignedFormat, doc.Date, doc.Staff, doc.Time),
                    string.Format(CardFormat, desk.PatientId), Intent.Document) { Document = doc };
            }

            yield break;
        }

        if (module == Module.Pharmacy)
        {
            yield return new WorkRow(Stock, string.Format(UnitFormat, store.Stock), OpenStock,
                    role == Role.Nurse ? Intent.Action : Intent.Info)
                { Step = Step.Supply, Id = desk.PatientId };
        }

        if (module == Module.Pharmacy)
        {
            foreach (var item in store.Inventory.Journal(role))
            {
                yield return new WorkRow(item.Lot, item.Details, item.Units.ToString("+0;-0;0"));
            }
        }

        foreach (var file in store.Active.Where(file => Permission.CanSee(role, file)))
        {
            var name = file.Person.Name;
            var id = file.Person.Id;
            var card = file.Person.Card;
            switch (module)
            {
                case Module.Observe when file.Observed:
                    var group = file.Group == Group.None ? NeedsGroup : string.Format(GroupFormat, (int)file.Group);
                    var eventText = file.NoticeDue.HasValue ? string.Format(Inform, file.NoticeDue) :
                        file.NextVisit.HasValue ? string.Format(Monitoring, file.NextVisit) : Observed;
                    yield return new WorkRow(name, eventText, group, Intent.Patient) { Id = id };
                    break;
                case Module.Boards when file.Commission == CommissionStatus.Pending || file.ReviewDue.HasValue:
                    var due = file.ReviewDue.HasValue ? string.Format(DateHint, file.ReviewDue) : Submit;
                    yield return new WorkRow(name, due, card, Intent.Patient) { Id = id };
                    break;
                case Module.Ward when file.Ward is Admission.Referred or Admission.Present:
                    yield return new WorkRow(name, file.Bed == 0 ? Waiting : string.Format(WardFormat, file.Bed),
                        card, Intent.Patient) { Id = id };
                    break;
                case Module.Pharmacy when file.PendingMedication:
                    yield return new WorkRow(name, Order, card, Intent.Patient) { Id = id };
                    break;
                case Module.Visits when file.HomeRequested:
                    yield return new WorkRow(name, Travel, card, Intent.Patient) { Id = id };
                    break;
            }
        }
    }
}
