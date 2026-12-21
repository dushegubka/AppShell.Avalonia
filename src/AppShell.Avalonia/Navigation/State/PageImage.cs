namespace AppShell.Avalonia.Navigation.State;

/// <summary>Detached input and application state. No live controls or navigation scopes.</summary>
internal sealed record PageImage(PageReplay? Replay, object? State, Dictionary<string, PageImage[]>? Regions);
