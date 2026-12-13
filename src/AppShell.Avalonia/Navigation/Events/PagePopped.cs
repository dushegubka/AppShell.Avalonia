namespace AppShell.Avalonia.Navigation.Events;

public sealed record PagePopped(PageDestination Removed, PageDestination Current) : ShellNavigationEvent;
