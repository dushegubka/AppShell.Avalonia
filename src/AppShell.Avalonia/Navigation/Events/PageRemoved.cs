namespace AppShell.Avalonia.Navigation.Events;

public sealed record PageRemoved(PageDestination Removed) : ShellNavigationEvent;
