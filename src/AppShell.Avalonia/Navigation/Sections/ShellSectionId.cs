namespace AppShell.Avalonia.Navigation;

public readonly record struct ShellSectionId(string Value)
{
    public override string ToString() => Value ?? string.Empty;
}
