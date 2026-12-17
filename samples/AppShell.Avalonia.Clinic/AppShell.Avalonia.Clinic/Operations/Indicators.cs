namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Simulation;
using global::AppShell.Avalonia.Clinic.Records;

public sealed class Indicators
{
    internal Indicators(ClinicStore store)
    {
        Activity = AnnualActivity.Calculate(store.Additions);
        var diagnoses = store.Additions.Where(entry => entry.Kind == Step.Diagnose).ToArray();
        NewDiagnoses = diagnoses.Select(item => item.PatientId).Distinct().Count();
        DiagnosisEntries = diagnoses.Length;
        ObservedByGroup = store.Active.Where(file => file.Observed).GroupBy(file => file.Group)
            .ToDictionary(group => group.Key, group => group.Count());
        People = store.PatientCount;
        Documents = Patients.Count * Archive.Documents + store.Additions.Count();
        Encounters = Patients.Count * Archive.Visits + store.Additions.Count(item => item.Kind == Step.Visit);
        Decisions = Archive.Reviews + store.Additions.Count(item => item.Kind is
            Step.Decline or Step.Continue or Step.Stop or Step.Establish);
        Monitoring = store.Active.Count(file => file.Observed);
        Due = store.Active.Count(file => file.NextVisit <= DemoCalendar.Today);
        Beds = store.Active.Count(file => file.Bed > 0);
        Booked = store.Active.Count(file =>
            file.VisitDate == DemoCalendar.Today && file.Attendance != Attendance.Cancelled);
    }

    public IReadOnlyList<AnnualActivity> Activity { get; }
    public int People { get; }
    public int NewDiagnoses { get; }
    public int DiagnosisEntries { get; }
    public IReadOnlyDictionary<Group, int> ObservedByGroup { get; }
    public int Documents { get; }
    public int Encounters { get; }
    public int Decisions { get; }
    public int Monitoring { get; }
    public int Due { get; }
    public int Beds { get; }
    public int Booked { get; }
}
