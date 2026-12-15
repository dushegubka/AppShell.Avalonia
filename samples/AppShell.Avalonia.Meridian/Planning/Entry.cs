namespace AppShell.Avalonia.Meridian.Planning;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed record Entry(Flight Flight, int Affected, bool Reverted);
