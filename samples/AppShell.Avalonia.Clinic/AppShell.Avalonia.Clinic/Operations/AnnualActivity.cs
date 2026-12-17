namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed class AnnualActivity
{
    private const string Caption = "{0} г. · приёмов {1:N0} · документов {2:N0}";

    private AnnualActivity(int year)
    {
        Year = year;
    }

    public int Year { get; }
    public int Visits { get; private set; }
    public int Documents { get; private set; }
    public bool Current => Year == DemoCalendar.Today.Year;
    public string Hint => string.Format(DemoCalendar.Culture, Caption, Year, Visits, Documents);
    public double Height { get; private set; }

    internal static IReadOnlyList<AnnualActivity> Calculate(IEnumerable<Entry> additions)
    {
        var result = new SortedDictionary<int, AnnualActivity>();

        void Add(Entry entry, int weight)
        {
            var year = entry.At.Year;
            if (!result.TryGetValue(year, out var item))
            {
                item = new AnnualActivity(year);
                result.Add(year, item);
            }

            item.Documents += weight;
            if (entry.Kind == Step.Visit)
            {
                item.Visits += weight;
            }
        }

        // All synthetic adults share six schedules. Count each schedule once with its exact multiplicity.
        for (var id = 1; id <= 18; id++)
        {
            var weight = id <= 12 ? 1 : (Patients.Count - id) / 6 + 1;
            foreach (var entry in Archive.Generate(Patients.Get(id)))
            {
                Add(entry, weight);
            }
        }

        foreach (var entry in additions)
        {
            Add(entry, 1);
        }

        var peak = result.Values.Max(item => item.Documents);
        foreach (var item in result.Values)
        {
            item.Height = 88d * item.Documents / peak;
        }

        return result.Values.ToArray();
    }
}
