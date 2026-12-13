namespace AppShell.Avalonia.Navigation.Events;

public sealed record NavigationFailed(PageDestination? From, PageDestination? Target, Exception Error)
    : ShellNavigationEvent;
