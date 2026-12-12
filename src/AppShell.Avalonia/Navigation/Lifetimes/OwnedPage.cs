namespace AppShell.Avalonia.Navigation.Lifetimes;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed record OwnedPage(
    ShellSection Section,
    IAsyncDisposable? Lifetime,
    Func<NavigatingFromEventArgs, Task>? Guard,
    Action? OnRemoved,
    ShellPageScope? Scope = null,
    bool RemoveOnSectionRemoval = false,
    ShellPageOptions? Options = null);
