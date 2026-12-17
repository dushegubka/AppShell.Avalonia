namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

internal static class CaseChanges
{
    internal static CaseFile Apply(CaseFile file, Request request)
    {
        var today = DemoCalendar.Today;
        var updated = request.Step switch
        {
            Step.Waitlist => file with { WaitingList = true },
            Step.Book or Step.Reschedule => file with
            {
                WaitingList = false,
                VisitDate = request.Date,
                VisitTime = request.Time,
                Consented = request.Step == Step.Reschedule && file.Consented,
                Refused = request.Step == Step.Reschedule && file.Refused,
                Attendance = Attendance.Booked
            },
            Step.Cancel => file with { Attendance = Attendance.Cancelled },
            Step.Miss => file with { Attendance = Attendance.Missed },
            Step.Arrive => file with { Attendance = Attendance.Waiting },
            Step.Visit => file with { Attendance = Attendance.Complete },
            Step.Transfer => file with { Person = file.Person with { Area = request.Number } },
            Step.Consent or Step.Representative => file with { Consented = true, Refused = false },
            Step.Refuse => file with
            {
                Consented = false, Refused = true, AwaitingReport = false, PendingMedication = false
            },
            Step.Refer => file with { AwaitingReport = true },
            Step.Assess => file with { AwaitingReport = false, HasAssessment = true },
            Step.Rehab => file with { Rehabilitation = true },
            Step.Epicrisis or Step.Diagnose when request.Verified && !file.Observed => file with
            {
                ReviewDue = file.ReviewDue ?? DemoCalendar.AddWorkdays(today, 3)
            },
            Step.SubmitBoard => file with { Commission = CommissionStatus.Pending },
            Step.Revise => file with { Commission = CommissionStatus.Returned },
            Step.Establish => file with
            {
                Commission = CommissionStatus.Decided,
                Since = today,
                ReviewDue = null,
                NoticeDue = DemoCalendar.AddWorkdays(today, 10)
            },
            Step.Stop => file with
            {
                Commission = CommissionStatus.Decided,
                Since = null,
                Group = Group.None,
                ReviewDue = null,
                NoticeDue = null,
                NextVisit = null
            },
            Step.Decline or Step.Continue => file with { Commission = CommissionStatus.Decided, ReviewDue = null },
            Step.Notice => file with { NoticeDue = null },
            Step.Classify => file with
            {
                Group = request.Group,
                NextVisit = DemoCalendar.Next(request.Group, file.Since!.Value, today, first: true)
            },
            Step.FollowUp => file with
            {
                NextVisit = DemoCalendar.Next(file.Group, file.Since!.Value, today)
            },
            Step.Outreach => file with { HomeRequested = true },
            Step.Home => file with { HomeRequested = false },
            Step.Prescribe => file with { PendingMedication = true },
            Step.Dispense => file with { PendingMedication = false },
            Step.Referral => file with { Ward = Admission.Referred },
            Step.Admit => file with { Ward = Admission.Present, Bed = request.Number },
            Step.Discharge => file with { Ward = Admission.Discharged, Bed = 0 },
            Step.RequestCopy => file with { CopyRequested = true },
            Step.ReleaseCopy => file with { CopyRequested = false },
            Step.Application => file with { ApplicationOpen = true, CourtRecorded = false },
            Step.Review => file with { ApplicationOpen = false },
            Step.Court => file with { CourtRecorded = true },
            _ => file
        };

        return updated with { Version = file.Version + 1 };
    }
}
