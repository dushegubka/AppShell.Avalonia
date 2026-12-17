namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

/// <summary>Single in-process, UI-thread demo. Windows share changes, never their navigation or credentials.</summary>
public sealed class ClinicStore
{
    public const int Beds = 16;
    private const string ReadChart = "Открытие карты";
    private const string ReadDocuments = "Чтение документов";
    private const string Print = "Экспорт учебной копии";
    private const string RegisterPatient = "Регистрация";
    private const string WriteDraft = "Сохранение черновика";
    private readonly Dictionary<int, CaseFile> _cases = [];
    private readonly Dictionary<int, List<Entry>> _journal = [];
    private readonly Dictionary<(Role Role, int Id), VisitDraft> _drafts = [];
    private readonly AuditTrail _audit = new();
    private int _sequence;

    public ClinicStore()
    {
        Team = new Roster(_audit);
        Exchange = new Outbox(_audit);
        for (var id = 1; id <= 12; id++)
        {
            _cases.Add(id, CaseFile.Seed(Patients.Get(id)));
        }
    }

    public Roster Team { get; }
    public Outbox Exchange { get; }
    public Indicators? Statistics(Role role) => Permission.Reports(role) ? new Indicators(this) : null;
    public PatientDirectory Directory(Role role) => new(Active, role);

    public int PatientCount { get; private set; } = Patients.Count;
    public StockLedger Inventory { get; } = new();
    public int Stock => Inventory.Balance;
    public event EventHandler<Change>? Changed;
    public int Version(int id) => _cases.GetValueOrDefault(id)?.Version ?? 0;
    internal IEnumerable<CaseFile> Active => _cases.Values;
    internal IEnumerable<Entry> Additions => _journal.Values.SelectMany(items => items);

    private CaseFile? Lookup(int id) => _cases.TryGetValue(id, out var file) ? file :
        id is > 0 and <= Patients.Count ? CaseFile.Seed(Patients.Get(id)) : null;

    public Patient? Identify(Role role, int id)
    {
        var file = Lookup(id);
        return file is not null && Permission.CanSee(role, file) ? file.Person : null;
    }

    public CaseFile? Read(Role role, int id)
    {
        var file = Lookup(id);
        var allowed = file is not null && Permission.Chart(role, file);
        _audit.Record(role, id, ReadChart, !allowed);
        return !allowed
            ? null
            : role switch
            {
                Role.Psychiatrist or Role.Child or Role.Head or Role.Commission => file,
                Role.Nurse => new CaseFile
                {
                    Person = file!.Person, Ward = file.Ward, PendingMedication = file.PendingMedication,
                    Bed = file.Bed, HomeRequested = file.HomeRequested, Version = file.Version
                },
                _ => new CaseFile { Person = file!.Person, Version = file.Version }
            };
    }

    public IReadOnlyList<Entry> History(Role role, int id)
    {
        var file = Lookup(id);
        if (file is null || !Permission.Chart(role, file))
        {
            _audit.Record(role, id, ReadDocuments, true);
            return [];
        }

        _audit.Record(role, id, ReadDocuments);
        IEnumerable<Entry> additions = _journal.TryGetValue(id, out var entries)
            ? entries.AsEnumerable().Reverse()
            : [];
        var all = additions.Concat(Archive.Generate(file.Person)).ToArray();
        var visible = all.Where(item => item.Kind != Step.Amend && Permission.Document(role, item))
            .Select(item => item.Revision).ToHashSet();
        // An amendment inherits the permissions of its original entry, including successive amendments.
        foreach (var item in all.Reverse())
        {
            if (item.Corrects is { } source && visible.Contains(source))
            {
                visible.Add(item.Revision);
            }
        }

        return all.Where(item => visible.Contains(item.Revision)).ToArray();
    }

    public Entry? ForPrint(Role role, int id, int revision)
    {
        var item = History(role, id).FirstOrDefault(entry => entry.Revision == revision);
        _audit.Record(role, id, Print, item is null);
        return item;
    }

    public IReadOnlyList<AuditEvent> Audit(Role role) => _audit.Read(role);

    public VisitDraft Draft(Role role, int id) => CanDraft(role, id)
        ? _drafts.GetValueOrDefault((role, id), VisitDraft.Empty)
        : VisitDraft.Empty;

    private bool CanDraft(Role role, int id) =>
        role is Role.Psychiatrist or Role.Child && Identify(role, id) is not null;

    public bool SaveDraft(Role role, int id, VisitDraft value)
    {
        var allowed = CanDraft(role, id);
        _audit.Record(role, id, WriteDraft, !allowed);
        if (allowed)
        {
            _drafts[(role, id)] = value;
        }

        return allowed;
    }

    public IReadOnlyList<Booking> Schedule(Role role, DateOnly date) => Active
        .Where(file => file.VisitDate == date && file.VisitTime.HasValue &&
                       file.Attendance != Attendance.Cancelled && Permission.CanSee(role, file))
        .OrderBy(file => file.VisitTime)
        .Select(file => new Booking(file.Person, date, file.VisitTime!.Value, file.Attendance)).ToArray();

    public IReadOnlyList<Job> Tasks(Role role) => Active.SelectMany(file => Worklist.For(file, role))
        .OrderBy(job => job.Due).ToArray();

    public IReadOnlyList<Procedure> Available(Role role, int id)
    {
        var file = Lookup(id);
        if (file is null || !Permission.CanSee(role, file))
        {
            return [];
        }

        return Procedure.All.Where(item =>
            item.Step != Step.Supply && item.Permits(role) && CaseRules.Applicable(file, item.Step)).ToArray();
    }

    public Receipt Register(Role role, string name, DateOnly birth)
    {
        if (role != Role.Registrar)
        {
            _audit.Record(role, 0, RegisterPatient, true);
            return new Receipt(Status.Forbidden);
        }

        var clean = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length is < 4 or > 90 || !clean.Contains(' ') || birth > DemoCalendar.Today ||
            birth < DemoCalendar.Today.AddYears(-110))
        {
            return new Receipt(Status.Required);
        }

        var duplicate = _cases.Values.FirstOrDefault(c => c.Person.Birth == birth &&
                                                          string.Equals(c.Person.Name, clean,
                                                              StringComparison.OrdinalIgnoreCase));
        if (duplicate is not null)
        {
            return new Receipt(Status.Duplicate, duplicate.Person.Id);
        }

        var match = Patients.Match(clean, birth);
        if (match.HasValue)
        {
            return new Receipt(Status.Duplicate, match.Value);
        }

        var person = new Patient(++PatientCount, clean, birth, 4);
        _cases.Add(person.Id, CaseFile.Seed(person));
        _audit.Record(role, person.Id, RegisterPatient);
        Changed?.Invoke(this, new Change(person.Id, Step.Book, role));
        return new Receipt(Status.Done, person.Id);
    }

    public Receipt Submit(Role role, Request request)
    {
        var id = request.PatientId;
        if (!Enum.IsDefined(request.Step))
        {
            return new Receipt(Status.Missing);
        }

        var spec = Procedure.For(request.Step);
        if (request.Step == Step.Supply)
        {
            var supplied = Inventory.Receive(role, request);
            _audit.Record(role, 0, spec.Label, supplied != Status.Done);
            if (supplied == Status.Done)
            {
                Changed?.Invoke(this, new Change(0, Step.Supply, role));
            }

            return new Receipt(supplied);
        }

        var file = Lookup(id);
        if (file is null || !Permission.CanSee(role, file) || !spec.Permits(role))
        {
            _audit.Record(role, id, spec.Label, true);
            return new Receipt(Status.Forbidden);
        }

        var status = CaseRules.Validate(file, request, Active, Stock);
        if (request.Step == Step.Visit && _drafts.TryGetValue((role, id), out var draft) &&
            draft.Document.Trim() != request.Note.Trim())
        {
            status = Status.Stale;
        }

        if (request.Step == Step.Amend && !History(role, id).Any(item =>
                item.Author == role && item.Revision == request.Number))
        {
            status = Status.Sequence;
        }

        _audit.Record(role, id, spec.Label, status != Status.Done);
        if (status != Status.Done)
        {
            return new Receipt(status);
        }

        var updated = CaseChanges.Apply(file, request);
        var entry = new Entry
        {
            PatientId = id, Revision = updated.Version, Kind = request.Step, Author = role,
            At = DemoCalendar.Today.ToDateTime(new TimeOnly(9, 40)).AddSeconds(++_sequence),
            Text = RecordText.Format(request), Corrects = request.Step == Step.Amend ? request.Number : null
        };
        _cases[id] = updated;
        if (!_journal.TryGetValue(id, out var entries))
        {
            entries = [];
            _journal.Add(id, entries);
        }

        entries.Add(entry);


        Exchange.Enqueue(request.Step switch
        {
            Step.Establish or Step.Stop => Channel.Registry,
            Step.Prescribe => Channel.Prescription,
            _ => Channel.Records
        });
        if (request.Step == Step.Dispense)
        {
            Inventory.Dispense(id);
        }

        if (request.Step == Step.Visit)
        {
            _drafts.Remove((role, id));
        }

        Changed?.Invoke(this, new Change(id, request.Step, role));
        return new Receipt(Status.Done, id);
    }
}
