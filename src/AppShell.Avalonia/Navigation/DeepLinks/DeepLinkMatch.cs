namespace AppShell.Avalonia.Navigation.DeepLinks;

public sealed record DeepLinkMatch(Uri Uri, string Pattern, object Target, object? Input, DeepLinkValues Values);
