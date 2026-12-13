namespace AppShell.Avalonia.Navigation.Events;

using Sections;

public sealed record SectionReset(ShellSectionId? Section) : ShellNavigationEvent;
