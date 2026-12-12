namespace AppShell.Avalonia.Navigation.DeepLinks;

public sealed record DeepLinkOptions
{
    public bool IgnoreCase { get; init; }
    public bool IgnoreTrailingSlash { get; init; }
    public bool IgnoreUnknownParameters { get; init; }
    public int MaxUriLength { get; init; } = 8192;
    public int MaxParameters { get; init; } = 64;
    public DeepLinkDuplicates Duplicates { get; init; }
}
