namespace AppShell.Avalonia.Navigation.State;

using Sections;

/// <summary>One window's active section and bottom-first page stacks, indexed by stable section ID.
/// The application owns the format, storage, user identity and authorization.</summary>
public sealed record NavigationState<TPayload>(
    ShellSectionId? ActiveSection,
    IReadOnlyDictionary<string, IReadOnlyList<PageState<TPayload>>> Sections);
