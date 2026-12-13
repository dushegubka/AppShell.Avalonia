namespace AppShell.Avalonia.Navigation.Events;

public enum EventExecution
{
    /// <summary>Start the handler on the thread pool, including code before its first await.</summary>
    Background,

    /// <summary>Dispatch the handler to the UI thread after synchronous delivery.</summary>
    UI
}
