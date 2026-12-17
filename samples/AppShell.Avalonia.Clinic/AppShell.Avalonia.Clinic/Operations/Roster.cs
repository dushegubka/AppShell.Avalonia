namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class Roster
{
    private const string Leave = "Замещение в подразделении";
    private readonly AuditTrail _audit;
    private readonly Employee[] _staff;

    public static IReadOnlyList<string> Units { get; } =
    [
        "Взрослое отделение", "Детское отделение", "Регистратура", "Дневной стационар",
        "Психотерапия", "Психологическая служба", "Реабилитация", "Выездная служба",
        "Комиссии", "Социальная служба", "Медицинская статистика", "Архив",
        "Администрация", "Информационная безопасность", "ИТ-служба"
    ];

    internal Roster(AuditTrail audit)
    {
        _audit = audit;
        _staff = Enumerable.Range(1, 250).Select(index =>
        {
            var workplace = Workplace.All[(index - 1) % Workplace.All.Count];
            return new Employee
            {
                Id = index, Role = workplace.Role, Unit = Units[UnitOf(workplace.Role, index)],
                Name = index <= Workplace.All.Count ? workplace.Clinician : Patients.Get(index * 17).ShortName
            };
        }).ToArray();
    }

    private static int UnitOf(Role role, int index) => role switch
    {
        Role.Psychiatrist => index <= 14 ? 0 : ((index / 14) % 3) switch { 0 => 0, 1 => 3, _ => 7 },
        Role.Registrar => 2,
        Role.Child => 1,
        Role.Therapist => 4,
        Role.Psychologist => 5,
        Role.Social => index % 3 == 0 ? 6 : 9,
        Role.Nurse => index % 3 == 0 ? 3 : 0,
        Role.Commission => 8,
        Role.Statistician => 10,
        Role.Archivist => 11,
        Role.Security => 13,
        Role.Administrator => 14,
        _ => 12
    };

    public IReadOnlyList<Employee> List(Role role) => Permission.Staff(role) ? _staff.ToArray() : [];

    public event EventHandler? Changed;

    public Status ToggleLeave(Role role, int id)
    {
        var allowed = role is Role.Head or Role.Chief;
        _audit.Record(role, id, Leave, !allowed);
        if (!allowed)
        {
            return Status.Forbidden;
        }

        if (id < 1 || id > _staff.Length)
        {
            return Status.Missing;
        }

        var member = _staff[id - 1];
        var replacement = _staff.FirstOrDefault(e => e.Role == member.Role && e.Unit == member.Unit &&
                                                     !e.Away && e.Id != id &&
                                                     !_staff.Any(other => other.Substitute == e.Id));
        if (!member.Away && (replacement is null || _staff.Any(e => e.Substitute == member.Id)))
        {
            return Status.Conflict;
        }

        _staff[id - 1] = member with { Away = !member.Away, Substitute = member.Away ? null : replacement?.Id };
        Changed?.Invoke(this, EventArgs.Empty);
        return Status.Done;
    }
}
