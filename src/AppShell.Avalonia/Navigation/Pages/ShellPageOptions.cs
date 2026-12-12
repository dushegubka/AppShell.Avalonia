namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Sections;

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
