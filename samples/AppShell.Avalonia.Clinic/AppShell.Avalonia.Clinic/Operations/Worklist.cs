namespace AppShell.Avalonia.Clinic.Operations;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Records;
using global::AppShell.Avalonia.Clinic.Simulation;

internal static class Worklist
{
    internal static IEnumerable<Job> For(CaseFile file, Role role)
    {
        if (!Permission.CanSee(role, file))
        {
            yield break;
        }

        var today = DemoCalendar.Today;

        Job Item(Step action, DateOnly? date = null) =>
            new() { PatientId = file.Person.Id, Action = action, Due = date ?? today };

        switch (role)
        {
            case Role.Registrar when file.WaitingList:
                yield return Item(Step.Book);
                break;
            case Role.Psychiatrist:
            case Role.Child:
                if (file.Commission == CommissionStatus.Returned ||
                    file.ReviewDue.HasValue && file.Commission != CommissionStatus.Pending)
                {
                    yield return Item(Step.SubmitBoard, file.ReviewDue);
                }

                if (file.Observed && file.Group == Group.None)
                {
                    yield return Item(Step.Classify);
                }

                if (file.NoticeDue.HasValue)
                {
                    yield return Item(Step.Notice, file.NoticeDue);
                }

                if (file.NextVisit.HasValue)
                {
                    yield return Item(Step.FollowUp, file.NextVisit);
                }

                if (file.Ward == Admission.Referred)
                {
                    yield return Item(Step.Admit);
                }

                if (file.HasAssessment && file.Commission == CommissionStatus.None &&
                    CaseRules.Applicable(file, Step.Visit))
                {
                    yield return Item(Step.Visit);
                }

                if (file.ApplicationOpen)
                {
                    yield return Item(Step.Review);
                }

                break;
            case Role.Psychologist when file.AwaitingReport:
                yield return Item(Step.Assess);
                break;
            case Role.Nurse:
                if (file.PendingMedication)
                {
                    yield return Item(Step.Dispense);
                }

                if (file.HomeRequested)
                {
                    yield return Item(Step.Home);
                }

                if (file.Ward == Admission.Present)
                {
                    yield return Item(Step.Rounds);
                }

                break;
            case Role.Commission when file.Commission == CommissionStatus.Pending:
                yield return Item(Step.SubmitBoard, file.ReviewDue);
                break;
            case Role.Archivist when file.CopyRequested:
                yield return Item(Step.ReleaseCopy);
                break;
            case Role.Therapist when file.Rehabilitation:
                yield return Item(Step.Therapy);
                break;
            case Role.Social when file.Rehabilitation:
                yield return Item(Step.Support);
                break;
        }
    }
}
