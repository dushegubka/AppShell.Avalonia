namespace AppShell.Avalonia.Clinic.Simulation;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Records;

public sealed class PatientDirectory
{
    private readonly Dictionary<int, CaseFile> _live;
    private readonly Role _role;

    internal PatientDirectory(IEnumerable<CaseFile> live, Role role)
    {
        _role = role;
        _live = [];
        _changed = [];
        foreach (var file in live)
        {
            _changed.Add(file.Person.Id);
            if (Permission.CanSee(role, file))
            {
                _live.Add(file.Person.Id, file);
            }
        }
    }

    private readonly HashSet<int> _changed;

    public Task<IReadOnlyList<Patient>> SearchAsync(string query, CancellationToken token) =>
        Task.Run<IReadOnlyList<Patient>>(() => Search(query.Trim(), token), token);

    private List<Patient> Search(string query, CancellationToken token)
    {
        const int Limit = 80;
        var found = new List<Patient>(Limit);
        if (!Permission.Directory(_role))
        {
            return found;
        }

        var trimmed = query.StartsWith("МК-", StringComparison.OrdinalIgnoreCase) ? query[3..] : query;
        var direct = int.TryParse(trimmed, out var number);
        foreach (var item in _live.Values)
        {
            if (Matches(item.Person))
            {
                found.Add(item.Person);
                if (found.Count == Limit)
                {
                    return found;
                }
            }
        }

        if (_role is Role.Psychiatrist or Role.Child or Role.Head or Role.Registrar)
        {
            var end = direct ? Math.Min(Patients.Count, number) : Patients.Count;
            for (var i = direct ? Math.Max(1, number) : 1; i <= end && found.Count < Limit; i++)
            {
                token.ThrowIfCancellationRequested();
                if (_changed.Contains(i))
                {
                    continue;
                }

                var person = Patients.Get(i);
                if (Matches(person) && Permission.CanSee(_role, CaseFile.Seed(person)))
                {
                    found.Add(person);
                }
            }
        }

        return found;

        bool Matches(Patient person) => direct
            ? person.Id == number
            : person.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
              person.Policy.Contains(query, StringComparison.OrdinalIgnoreCase) ||
              person.Insurance.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
