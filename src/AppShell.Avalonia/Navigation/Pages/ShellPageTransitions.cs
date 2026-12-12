namespace AppShell.Avalonia.Navigation.Pages;

using global::Avalonia.Animation;

/// <summary>
/// Overrides transitions when AppShell opens the page or navigates back from it. Null disables that transition.
/// </summary>
public sealed record ShellPageTransitions(IPageTransition? Forward, IPageTransition? Back);
