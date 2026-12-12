namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Sections;

internal readonly record struct PendingPageKey(
    ShellPageKey Key,
    ShellSectionId? Section,
    long SelectionVersion,
    ShellPageGroup? Group,
    Type? RegisteredPageType,
    Type ResultType,
    bool Replace,
    CancellationTokenSource? Attachment);
