namespace AppShell.Avalonia.Navigation.Events;

public sealed record ModalPagePopped(PageDestination Removed, PageDestination? Current) : ShellNavigationEvent;
