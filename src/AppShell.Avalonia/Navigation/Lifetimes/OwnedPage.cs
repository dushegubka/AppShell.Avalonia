namespace AppShell.Avalonia.Navigation.Lifetimes;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed record OwnedPage(
    NavigationPage Section,
    IAsyncDisposable? Lifetime,
    PageLeaveCallback? Guard,
    Action? OnRemoved,
    ShellPageScope? Scope = null,
    bool RemoveOnSectionRemoval = false,
    PageOptions? Options = null,
    object? Destination = null);
