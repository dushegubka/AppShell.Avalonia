namespace AppShell.Avalonia.Clinic.ViewModels.Forms;

using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class ActionForm : ViewModelBase
{
    private const string Discard = "Закрыть форму и отменить введённые изменения?";
    private const string AddName = "Фамилия, имя и отчество вымышленного пациента";
    private const string FirstLine = "Новая учебная карта";
    private const string VerifyPower = "Полномочия и документ проверены";
    private const string VerifyRule = "Есть основания по ст. 27 · контроль срока по п. 6";
    private const string VerifyLegal = "Основание и обязательные документы проверены";
    private const string VisitInfo = "Протокол останется в карте с указанием автора и версии.";
    private const string InitialInfo = "Используйте только вымышленные сведения.";
    private const string ConsentInfo = "Ст. 11 Закона № 3185-1. Зафиксируйте объём согласия и кто его предоставил.";

    private const string BoardInfo =
        "Ст. 27 Закона № 3185-1. Внесите состав комиссии врачей-психиатров и мотивированное решение.";

    private const string BasisInfo =
        "Ст. 23–25 Закона № 3185-1. Зафиксируйте только состоявшуюся процедуру и её основание. При необходимости укажите судебный акт.";

    private const string NoTransmission =
        "Учебная фиксация. Уведомления и документы за пределы программы не отправляются.";

    private const string OrderInfo =
        "Демо · учебный препарат А, одна условная единица. Клинические рекомендации не формируются.";

    private const string NumberLabel = "Номер";
    private const string WardLabel = "Место в стационаре · 1–16";
    private const string AreaLabel = "Новый участок · 1–40";
    private const string Quantity = "Количество единиц";
    private const string DateOfBirth = "Дата рождения";
    private const string InvalidExpiry = "Выберите срок годности позже учебной даты";
    private const string Expiry = "Срок годности";
    private const string Pharmacy = "Склад · учебный препарат А";
    private const string DateOfBooking = "Дата посещения";
    private const string Sign = "Подписать в демо";
    private const string Create = "Создать карту";
    private const string Slot = "Записать";
    private readonly OverlayContext<EditContext, Receipt> _context;
    private readonly EditContext _request;
    private readonly ClinicStore _clinic;
    private bool _submitting;

    public ActionForm(OverlayContext<EditContext, Receipt> context)
    {
        _context = context;
        _request = context.Input;
        _clinic = _request.Clinic;
        Note = _request.Text;
        Date = new DateTimeOffset(
            (IsNew ? DemoCalendar.Today.AddYears(-28) :
                Kind == Step.Supply ? DemoCalendar.Today.AddMonths(6) : DemoCalendar.Today)
            .ToDateTime(TimeOnly.MinValue));
        Number = _request.Reference ?? 1;
        var initialDate = Date;
        var initialNumber = Number;
        context.CanDismissAsync = request => string.Equals(Note, _request.Text, StringComparison.Ordinal) &&
                                             Date == initialDate && Number == initialNumber &&
                                             Time == new TimeSpan(14, 0, 0) &&
                                             GroupIndex == -1 && !Verified
            ? ValueTask.FromResult(true)
            : new ValueTask<bool>(request.ConfirmAsync(Discard));
    }

    private Step? Kind => _request.Kind;
    public bool IsNew => Kind is null;
    public bool IsVisit => Kind == Step.Visit;
    public bool IsBooking => Kind is Step.Book or Step.Reschedule;
    public bool NeedsDate => IsNew || IsBooking || Kind == Step.Supply;
    public bool NeedsNumber => Kind is Step.Admit or Step.Transfer or Step.Supply;
    public bool NeedsGroup => Kind == Step.Classify;

    public bool NeedsCheck => Kind is Step.Representative or Step.Court or Step.ReleaseCopy or
        Step.Review or Step.Mandate or Step.Hospital or Step.Diagnose or Step.Epicrisis;

    public string Verify => Kind switch
    {
        Step.Representative or Step.ReleaseCopy => VerifyPower,
        Step.Diagnose or Step.Epicrisis => VerifyRule,
        _ => VerifyLegal
    };

    public string DateLabel => IsNew ? DateOfBirth : Kind == Step.Supply ? Expiry : DateOfBooking;
    public string SubmitText => IsNew ? Create : IsBooking ? Slot : Sign;
    public string Title => IsNew ? Catalog.AddPerson : Procedure.For(Kind!.Value).Label;
    public string Prompt => IsNew ? AddName : Procedure.For(Kind!.Value).Prompt;

    public string Identity => Kind == Step.Supply ? Pharmacy :
        _request.Patient is { } p ? string.Join("  ·  ", p.ShortName, p.Card) : FirstLine;

    public string NumberTitle => Kind switch
    {
        Step.Admit => WardLabel, Step.Transfer => AreaLabel, Step.Supply => Quantity, _ => NumberLabel
    };

    public string Info => Kind switch
    {
        Step.Consent or Step.Representative => ConsentInfo,
        Step.Visit => VisitInfo,
        Step.Establish or Step.Decline or Step.Continue or Step.Stop => BoardInfo,
        Step.Application or Step.Review => BasisInfo,
        Step.Notice or Step.ReleaseCopy or Step.Court or Step.Hospital or Step.Mandate => NoTransmission,
        Step.Prescribe or Step.Dispense => OrderInfo,
        _ => InitialInfo
    };

    public IReadOnlyList<string> Groups { get; } = ["Д-1", "Д-2", "Д-3", "Д-4", "Д-5"];
    public DateTimeOffset? Date { get; set; }
    public TimeSpan? Time { get; set; } = new TimeSpan(14, 0, 0);
    public decimal? Number { get; set; }
    public int GroupIndex { get; set; } = -1;
    public bool Verified { get; set; }
    public string Note { get; set; }

    [ObservableProperty] public partial string Error { get; private set; } = "";

    internal void Withdraw(int id)
    {
        if (!_submitting && _request.Patient?.Id == id)
        {
            Note = string.Empty;
            _context.Complete(new Receipt(Status.Forbidden));
        }
    }

    [RelayCommand]
    private void Submit()
    {
        var date = Date.HasValue ? DateOnly.FromDateTime(Date.Value.DateTime) : (DateOnly?)null;
        _submitting = true;
        var result = IsNew
            ? _clinic.Register(_request.Role, Note, date ?? default)
            : _clinic.Submit(_request.Role, new Request(_request.Patient?.Id ?? 0, _request.Version, Kind!.Value, Note)
            {
                Date = date, Time = Time is { } time ? TimeOnly.FromTimeSpan(time) : null,
                Number = _request.Reference ?? (int)Math.Clamp(Number ?? 0, 0, 1000),
                Verified = Verified, Group = (Group)(GroupIndex + 1)
            });
        _submitting = false;
        if (result.Success)
        {
            _context.Complete(result);
        }
        else
        {
            Error = result.Status == Status.InvalidDate && Kind == Step.Supply
                ? InvalidExpiry
                : result.Status.Explain();
        }
    }

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}
