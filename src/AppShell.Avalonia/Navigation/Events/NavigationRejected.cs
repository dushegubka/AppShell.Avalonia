namespace AppShell.Avalonia.Navigation.Events;

using Contracts;

public sealed record NavigationRejected(PageDestination? From, PageDestination? Target, NavigationResult Result)
    : ShellNavigationEvent;
