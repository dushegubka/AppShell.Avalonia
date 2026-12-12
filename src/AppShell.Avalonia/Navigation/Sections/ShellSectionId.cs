namespace AppShell.Avalonia.Navigation.Sections;

public readonly record struct ShellSectionId(string Value)
{
    public override string ToString() => Value ?? string.Empty;
}
