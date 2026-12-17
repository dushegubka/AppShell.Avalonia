namespace AppShell.Avalonia.Clinic.Records;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;

public sealed record Entry
{
    public required int PatientId { get; init; }
    public required int Revision { get; init; }
    public required Step Kind { get; init; }
    public required Role Author { get; init; }
    public required DateTime At { get; init; }
    public required string Text { get; init; }
    public int? Corrects { get; init; }
    public string Label => Procedure.For(Kind).Label;
    public string Date => At.ToString("dd MMM yyyy", DemoCalendar.Culture).Replace(" г.", "");
    public string Time => At.ToString("HH:mm");
    public string Staff => Workplace.For(Author).Clinician;
    public string Category => Workplace.For(Author).Name;
    public bool IsVisit => Kind is Step.Visit or Step.FollowUp;
    public bool IsReport => Kind is Step.Assess or Step.Therapy;
    public bool IsOrder => Kind is Step.Refer or Step.Prescribe or Step.Referral;
    public bool IsBoard => Procedure.For(Kind).Category is ActivityType.Board or ActivityType.Monitoring;
}
