namespace AppShell.Avalonia.Navigation;

using global::Avalonia.Animation;

/// <summary>Identifies a page entry within a section using application-defined value equality.</summary>
public readonly record struct ShellPageKey(object Value);

public enum ShellPageReuse
{
    AlwaysPush,
    ReuseCurrent,
    PopToExisting
}

/// <summary>
/// Overrides transitions when AppShell opens the page or navigates back from it. Null disables that transition.
/// </summary>
public sealed record ShellPageTransitions(IPageTransition? Forward, IPageTransition? Back);

public sealed class ShellPageOptions
{
    public ShellSectionId? Section { get; init; }

    /// <summary>Shares a lifetime across explicitly grouped pages of one shell session.</summary>
    public ShellPageGroup? Group { get; init; }

    /// <summary>Returns to the originating section on Back from the destination root after a successful cross-section opening.</summary>
    public bool ReturnToPreviousSectionOnBack { get; init; }

    public ShellPageKey? Key { get; init; }
    public ShellPageReuse Reuse { get; init; }
    public ShellPageTransitions? Transitions { get; init; }
}
