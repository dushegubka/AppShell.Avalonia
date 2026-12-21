namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using global::AppShell.Avalonia.Navigation.DeepLinks;

internal sealed record OrderLink(
    Guid Store,
    [DeepLinkParameter("order_id")] int Order = 42,
    string? Tab = null,
    int Page = 1,
    string?[]? Tag = null,
    [DeepLinkConverter<LinkCodeConverter>] LinkCode? Coupon = null,
    IReadOnlyList<int>? Groups = null,
    DayOfWeek Day = DayOfWeek.Monday,
    DateOnly? Date = null,
    Uri? ReceiptUrl = null,
    [DeepLinkParameter("#")] string? Fragment = null,
    string? View = "summary",
    [DeepLinkConverter<NullableLabelConverter>]
    string?[]? Labels = null);
