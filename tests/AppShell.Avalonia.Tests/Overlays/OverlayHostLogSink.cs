namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Logging;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class OverlayHostLogSink : ILogSink
{
    private readonly AppShellOverlayHost _host;

    internal OverlayHostLogSink(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal List<string> Messages { get; } = [];

    public bool IsEnabled(LogEventLevel level, string area) =>
        level == LogEventLevel.Warning && area == LogArea.Control;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        if (ReferenceEquals(source, _host))
        {
            Messages.Add(messageTemplate);
        }
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate,
        params object?[] propertyValues) => Log(level, area, source, messageTemplate);
}
