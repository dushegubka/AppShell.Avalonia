namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Contracts;

public readonly record struct DeepLinkResult(DeepLinkStatus Status, NavigationResult Navigation);
