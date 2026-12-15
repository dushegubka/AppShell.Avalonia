namespace AppShell.Avalonia.Meridian.Planning;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed record Revision(Flight Before, Flight After)
{
    public bool HandlingChanged => Before.Service != After.Service;
}
