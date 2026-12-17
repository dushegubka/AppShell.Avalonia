namespace AppShell.Avalonia.Clinic.Access;

using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

public static class Permission
{
    public static bool Directory(Role role) => role is Role.Registrar or Role.Psychiatrist or Role.Child
        or Role.Head or Role.Psychologist or Role.Nurse or Role.Commission or Role.Social or Role.Therapist
        or Role.Archivist;

    public static bool CanSee(Role role, CaseFile file) => role switch
    {
        Role.Head or Role.Registrar => true,
        Role.Child => file.Person.Area == 4 && file.Person.Child,
        Role.Psychiatrist => file.Person.Area == 4 && !file.Person.Child,
        Role.Nurse => file.Person.Area == 4 && (file.HasBooking || file.Observed || file.Ward == Admission.Present ||
                                                file.PendingMedication || file.HomeRequested),
        Role.Psychologist => file.AwaitingReport || file.HasAssessment,
        Role.Commission => file.Commission is CommissionStatus.Pending or CommissionStatus.Decided,
        Role.Therapist or Role.Social => file.Rehabilitation,
        Role.Archivist => file.CopyRequested,
        _ => false
    };

    public static bool Chart(Role role, CaseFile file) =>
        role is not (Role.Registrar or Role.Archivist) && CanSee(role, file);

    public static bool Document(Role role, Entry entry) => role switch
    {
        Role.Psychiatrist or Role.Child or Role.Head => true,
        Role.Commission => entry.Kind is Step.Visit
            or Step.Assess or Step.SubmitBoard or Step.Revise
            or Step.Establish or Step.Decline or Step.Continue
            or Step.Stop or Step.Classify or Step.FollowUp,
        Role.Psychologist => entry.Kind is Step.Refer
            or Step.Assess,
        Role.Nurse => entry.Kind is Step.Prescribe
            or Step.Dispense or Step.Outreach or Step.Home
            or Step.Reaction or Step.Rounds,
        Role.Therapist or Role.Social =>
            entry.Kind == Step.Rehab || entry.Author == role,
        _ => false
    };

    public static bool Reports(Role role) => role is Role.Statistician or Role.Chief or Role.Head;
    public static bool Staff(Role role) => role is Role.Chief or Role.Head or Role.Administrator;
    public static bool Exchange(Role role) => role is Role.Head or Role.Chief or Role.Administrator;
}
