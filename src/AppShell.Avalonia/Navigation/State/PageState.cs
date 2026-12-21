namespace AppShell.Avalonia.Navigation.State;

/// <summary>A persisted page and its named child stacks. A null RestoreKey refers only to
/// the existing root of a section or region. Child regions have their own bottom-first page lists.</summary>
public sealed record PageState<TPayload>(
    string? RestoreKey,
    int Version,
    StateValue<TPayload>? Input,
    StateValue<TPayload>? State,
    IReadOnlyDictionary<string, IReadOnlyList<PageState<TPayload>>>? Regions = null,
    Guid? GroupId = null);
