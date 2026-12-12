namespace AppShell.Avalonia.Navigation.Links;

public sealed record DeepLinkMatch(Uri Uri, string Pattern, object Target, object? Input, DeepLinkValues Values);
