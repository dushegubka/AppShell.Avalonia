namespace AppShell.Avalonia.Meridian.Planning;

public sealed record Message(int FlightId, string Code, string Sender, string Text);
