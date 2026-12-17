namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

internal static class CaseRules
{
    internal static Status Validate(CaseFile file, Request request, IEnumerable<CaseFile> cases, int stock)
    {
        if (request.Version != file.Version)
        {
            return Status.Stale;
        }

        if (string.IsNullOrWhiteSpace(request.Note) || request.Note.Length > 8192)
        {
            return Status.Required;
        }

        if (!Applicable(file, request.Step))
        {
            return Status.Sequence;
        }

        if (request.Step is Step.Visit or Step.Refer or Step.Prescribe or Step.Assess or Step.Therapy or Step.Admit
                or Step.Rehab &&
            !file.Consented)
        {
            return Status.Consent;
        }

        switch (request.Step)
        {
            case Step.Book:
            case Step.Reschedule:
                if (request.Time is not { } time || request.Date is not { } date ||
                    date < DemoCalendar.Today || date > DemoCalendar.Today.AddMonths(6) ||
                    time.Hour is < 8 or > 18 || !DemoCalendar.IsWorking(date))
                {
                    return Status.InvalidDate;
                }

                if (cases.Any(other => other.Person.Id != file.Person.Id && other.HasBooking &&
                                       other.Person.Area == file.Person.Area &&
                                       other.Person.Child == file.Person.Child &&
                                       other.VisitDate == date && other.VisitTime is { } start &&
                                       (start - time).Duration() < TimeSpan.FromMinutes(30)))
                {
                    return Status.Occupied;
                }

                break;

            case Step.Transfer when file.HasBooking && file.VisitTime is { } current &&
                                    cases.Any(other => other.HasBooking && other.Person.Area == request.Number &&
                                                       other.Person.Child == file.Person.Child &&
                                                       other.VisitDate == file.VisitDate &&
                                                       other.VisitTime is { } peer &&
                                                       (peer - current).Duration() < TimeSpan.FromMinutes(30)):
                return Status.Occupied;

            case Step.Consent when file.Person.Age < 15:
            case Step.Representative when !request.Verified:
                return Status.Representative;

            case Step.Classify when !Enum.IsDefined(request.Group) || request.Group == Group.None:
            case Step.Transfer when request.Number is < 1 or > 40 || request.Number == file.Person.Area:
            case Step.ReleaseCopy when !request.Verified:
            case Step.Court or Step.Mandate or Step.Hospital or Step.Review when !request.Verified:
                return Status.Required;

            case Step.Dispense when stock < 1:
                return Status.Capacity;


            case Step.Admit:
                if (request.Number is < 1 or > ClinicStore.Beds)
                {
                    return Status.Required;
                }

                if (cases.Any(other => other.Bed == request.Number))
                {
                    return Status.Occupied;
                }

                break;
        }

        return Status.Done;
    }

    internal static bool Applicable(CaseFile file, Step step) => step switch
    {
        Step.Waitlist => !file.HasBooking && !file.WaitingList,
        Step.Book => !file.HasBooking,
        Step.Reschedule or Step.Cancel => file.Attendance is Attendance.Booked or Attendance.Waiting,
        Step.Arrive or Step.Miss => file.Attendance == Attendance.Booked && file.VisitDate == DemoCalendar.Today,
        Step.Visit => file.Attendance is Attendance.InProgress or Attendance.Waiting,
        Step.Consent or Step.Representative => !file.Consented,
        Step.Refuse => !file.Refused,
        Step.Refer => !file.AwaitingReport,
        Step.Assess => file.AwaitingReport,
        Step.Therapy or Step.Support => file.Rehabilitation,
        Step.SubmitBoard => file.Commission != CommissionStatus.Pending,
        Step.Establish or Step.Decline => file.Commission == CommissionStatus.Pending && !file.Observed,
        Step.Continue or Step.Stop => file.Commission == CommissionStatus.Pending && file.Observed,
        Step.Revise => file.Commission == CommissionStatus.Pending,
        Step.Classify => file.Observed,
        Step.Notice => file.NoticeDue.HasValue,
        Step.FollowUp => file.Observed && file.Group != Group.None,
        Step.Home => file.HomeRequested,
        Step.Outreach => !file.HomeRequested,
        Step.Prescribe => !file.PendingMedication,
        Step.Dispense => file.PendingMedication && file.Consented,
        Step.Referral => file.Ward is Admission.None or Admission.Discharged,
        Step.Admit => file.Ward == Admission.Referred,
        Step.Discharge or Step.Rounds => file.Ward == Admission.Present,
        Step.Review => file.ApplicationOpen,
        Step.RequestCopy => !file.CopyRequested,
        Step.ReleaseCopy => file.CopyRequested,
        _ => true
    };
}
