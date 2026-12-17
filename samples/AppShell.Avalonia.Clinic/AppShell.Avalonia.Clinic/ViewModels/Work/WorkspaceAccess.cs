namespace AppShell.Avalonia.Clinic.ViewModels.Work;

using global::AppShell.Avalonia.Clinic.Access;

public static class WorkspaceAccess
{
    public static bool Allows(Role role, Module module) => module switch
    {
        Module.People or Module.Desk or Module.Inbox or Module.Actions => Permission.Directory(role),
        Module.Observe or Module.Boards => role is Role.Psychiatrist or Role.Child or Role.Head or Role.Commission,
        Module.Visits or Module.Ward or Module.Pharmacy => role is Role.Psychiatrist or Role.Child or Role.Nurse
            or Role.Head,
        Module.Law => role is Role.Head or Role.Psychiatrist or Role.Child,
        Module.Papers => Permission.Directory(role) && role is not Role.Registrar,
        Module.Team => Permission.Staff(role),
        Module.Metrics => Permission.Reports(role),
        Module.Sync => Permission.Exchange(role),
        Module.Audit => role == Role.Security,
        Module.Menu or Module.Roles or Module.Help or Module.Inside => true,
        _ => false
    };

    public static Module Home(Role role) => role switch
    {
        Role.Statistician or Role.Chief => Module.Metrics,
        Role.Administrator => Module.Team,
        Role.Security => Module.Audit,
        Role.Psychiatrist or Role.Child or Role.Head or Role.Registrar => Module.Desk,
        _ => Module.Inbox
    };
}
