namespace AppShell.Avalonia.Orbita.Journal;

public sealed record Option<T>(T Value, string Label) where T : struct, Enum
{
    public override string ToString() => Label;
}
