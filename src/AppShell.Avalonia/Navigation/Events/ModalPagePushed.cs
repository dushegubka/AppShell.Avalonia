namespace AppShell.Avalonia.Navigation.Events;

public sealed record ModalPagePushed(PageDestination? Previous, PageDestination Current) : ShellNavigationEvent;
