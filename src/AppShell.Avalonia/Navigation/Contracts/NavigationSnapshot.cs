namespace AppShell.Avalonia.Navigation;

public sealed record NavigationSnapshot(
    ShellSectionId? Section,
    object? CurrentContent,
    bool CanGoBack);
