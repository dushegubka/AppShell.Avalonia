namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Sections;

public sealed class ShellPageOptions
{
    public ShellSectionId? Section { get; init; }

    /// <summary>Allow a successful opening to give its region priority for Back. Defaults to true.</summary>
    public bool ActivateRegion { get; init; } = true;

    /// <summary>Shares a lifetime across explicitly grouped pages of one shell session.</summary>
    public ShellPageGroup? Group { get; init; }

    /// <summary>Returns to the originating section on Back from the destination root after a successful cross-section opening.</summary>
    public bool ReturnToPreviousSectionOnBack { get; init; }

    public ShellPageKey? Key { get; init; }
    public ShellPageReuse Reuse { get; init; }

    /// <summary>
    /// Controls overlapping openings with the same Key. Non-default policies require a stable key
    /// identifying the destination and its input. Reuse applies separately once the request runs.
    /// </summary>
    public ShellPageDuplicatePolicy DuplicatePolicy { get; init; }

    public ShellPageTransitions? Transitions { get; init; }

    internal ShellPageKey? LinkRequestKey { get; init; }
}
