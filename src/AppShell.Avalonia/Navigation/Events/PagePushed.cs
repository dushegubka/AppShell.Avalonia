namespace AppShell.Avalonia.Navigation.Events;

public sealed record PagePushed(PageDestination? Previous, PageDestination Current) : ShellNavigationEvent;
