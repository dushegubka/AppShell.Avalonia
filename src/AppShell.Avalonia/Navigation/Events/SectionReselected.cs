namespace AppShell.Avalonia.Navigation.Events;

using Sections;

public sealed record SectionReselected(ShellSectionId? Section) : ShellNavigationEvent;
