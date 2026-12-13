namespace AppShell.Avalonia.Navigation.Events;

public sealed record PageReplaced(PageDestination Previous, PageDestination Current) : ShellNavigationEvent;
