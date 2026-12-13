namespace AppShell.Avalonia.Navigation.Events;

/// <summary>Admission policy for a single asynchronous subscription.</summary>
public enum EventConcurrency
{
    /// <summary>Ignore new arrivals until the accepted handler has completed.</summary>
    SkipWhileBusy,

    /// <summary>Cancel the active run and retain only the last pending event.</summary>
    Latest,

    /// <summary>Process accepted events in arrival order.</summary>
    Sequential,

    /// <summary>Run up to the configured number of handlers concurrently.</summary>
    Parallel
}
