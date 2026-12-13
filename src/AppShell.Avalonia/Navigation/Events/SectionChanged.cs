namespace AppShell.Avalonia.Navigation.Events;

using Sections;

public sealed record SectionChanged(ShellSectionId? Previous, ShellSectionId? Current) : ShellNavigationEvent;
