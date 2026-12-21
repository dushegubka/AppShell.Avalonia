namespace AppShell.Avalonia.Notifications;

using System.ComponentModel;

internal static class ObserverDelivery
{
    internal static void Notify(EventHandler? listeners, object sender)
    {
        foreach (var listener in Delegate.EnumerateInvocationList(listeners))
        {
            try
            {
                listener(sender, EventArgs.Empty);
            }
            catch (Exception failure)
            {
                Report(failure);
            }
        }
    }

    internal static void Notify(PropertyChangedEventHandler? listeners, object sender, string propertyName)
    {
        if (listeners is null)
        {
            return;
        }

        Notify(listeners, sender, new PropertyChangedEventArgs(propertyName));
    }

    internal static void Notify(PropertyChangedEventHandler? listeners, object sender, PropertyChangedEventArgs args)
    {
        foreach (var listener in Delegate.EnumerateInvocationList(listeners))
        {
            try
            {
                listener(sender, args);
            }
            catch (Exception failure)
            {
                Report(failure);
            }
        }
    }

    internal static void Notify(EventHandler<Exception>? listeners, object? sender, Exception error)
    {
        foreach (var listener in Delegate.EnumerateInvocationList(listeners))
        {
            try
            {
                listener(sender, error);
            }
            catch (Exception failure)
            {
                Report(failure);
            }
        }
    }

    internal static void Report(Exception error)
    {
        try
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
        catch (Exception)
        {
            // Diagnostics must not interrupt delivery or cleanup.
        }
    }
}
