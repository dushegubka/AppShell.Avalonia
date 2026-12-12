namespace AppShell.Avalonia.Navigation.Lifetimes;

using global::AppShell.Avalonia.Controls;
using global::Avalonia.Controls;

internal sealed record OwnedPage(
    ShellSection Section,
    IAsyncDisposable? Lifetime,
    Func<NavigatingFromEventArgs, Task>? Guard,
    Action? OnRemoved,
    ShellPageScope? Scope = null,
    bool RemoveOnSectionRemoval = false,
    ShellPageOptions? Options = null);
