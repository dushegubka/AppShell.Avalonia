namespace AppShell.Avalonia.Navigation.Pages;

public sealed class ShellPageRequest
{
    private readonly Func<CancellationToken, ValueTask<ShellPageContent>> _create;

    public ShellPageRequest(object content, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        _create = _ => ValueTask.FromResult(new ShellPageContent(content, title));
    }

    public ShellPageRequest(Func<CancellationToken, ValueTask<ShellPageContent>> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _create = create;
    }

    public ShellPageOptions? Options { get; init; }

    internal Type? RegisteredPageType { get; init; }

    internal ValueTask<ShellPageContent> CreateAsync(CancellationToken cancellationToken) => _create(cancellationToken);
}
