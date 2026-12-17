namespace AppShell.Avalonia.Clinic.Records;

using global::AppShell.Avalonia.Clinic.Simulation;

public sealed record CaseFile
{
    public required Patient Person { get; init; }
    public int Version { get; init; }
    public bool WaitingList { get; init; }
    public bool Consented { get; init; }
    public bool Refused { get; init; }
    public bool AwaitingReport { get; init; }
    public bool HasAssessment { get; init; }
    public bool PendingMedication { get; init; }
    public bool Rehabilitation { get; init; }
    public bool HomeRequested { get; init; }
    public bool CopyRequested { get; init; }
    public bool ApplicationOpen { get; init; }
    public bool CourtRecorded { get; init; }
    public CommissionStatus Commission { get; init; }
    public Admission Ward { get; init; }
    public int Bed { get; init; }
    public DateOnly? ReviewDue { get; init; }
    public DateOnly? Since { get; init; }
    public bool Observed => Since.HasValue;
    public Group Group { get; init; }
    public DateOnly? NoticeDue { get; init; }
    public DateOnly? NextVisit { get; init; }
    public DateOnly? VisitDate { get; init; }
    public TimeOnly? VisitTime { get; init; }
    public Attendance Attendance { get; init; }
    public bool HasBooking => Attendance is Attendance.Booked or Attendance.Waiting or Attendance.InProgress;

    internal static CaseFile Seed(Patient person)
    {
        var file = new CaseFile { Person = person };
        var id = person.Id;
        if (id > 12)
        {
            return file;
        }

        return file with
        {
            VisitDate = DemoCalendar.Today,
            VisitTime = new TimeOnly(8, 30).AddMinutes((id > 9 ? id - 10 : id - 1) * 30),
            Attendance = id switch
            {
                1 or 2 => Attendance.Complete,
                3 => Attendance.InProgress,
                4 or 10 => Attendance.Waiting,
                _ => Attendance.Booked
            },
            Consented = id is 1 or 2 or 3 or 5 or 6 or 7 or 8,
            AwaitingReport = id == 5,
            Commission = id == 6 ? CommissionStatus.Pending : CommissionStatus.None,
            ReviewDue = id == 6 ? DemoCalendar.AddWorkdays(DemoCalendar.Today, 3) : null,
            Since = id == 7 ? DemoCalendar.Today.AddMonths(-4) : null,
            NextVisit = id == 7 ? DemoCalendar.Today : null,
            Group = id == 7 ? Group.D1 : Group.None,
            Ward = id == 8 ? Admission.Present : Admission.None,
            Bed = id == 8 ? 4 : 0,
            Rehabilitation = id == 2,
            HomeRequested = id == 7,
            CopyRequested = id == 9
        };
    }
}
