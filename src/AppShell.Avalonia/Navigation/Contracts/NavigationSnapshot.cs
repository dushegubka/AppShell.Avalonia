namespace AppShell.Avalonia.Navigation.Contracts;

using global::AppShell.Avalonia.Navigation.Sections;

public sealed record NavigationSnapshot(
    ShellSectionId? Section,
    object? CurrentContent,
    bool CanGoBack);
