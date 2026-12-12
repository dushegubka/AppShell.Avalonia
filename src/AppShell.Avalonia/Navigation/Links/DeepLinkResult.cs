namespace AppShell.Avalonia.Navigation.Links;

using global::AppShell.Avalonia.Navigation.Contracts;

public readonly record struct DeepLinkResult(DeepLinkStatus Status, NavigationResult Navigation);
