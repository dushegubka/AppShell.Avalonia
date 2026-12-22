namespace AppShell.Avalonia.Navigation.Pages;

using Registration;
using System.Runtime.CompilerServices;

/// <summary>Describes a single page or an asynchronous page factory. Use the typed overload for generated targets.</summary>
public sealed class ShellPageRequest
{
    private const string InvalidContent =
        "Pass a generated address to a typed navigation method and a prepared page directly to PushAsync.";

    private const string FactoryRequired =
        "Use a page factory for Lifetime with Reuse or Join. An existing opening may be used instead.";

    // An eager lifetime can appear in more than one request, even across windows.
    // Remember consumption without keeping the resource alive.
    private static readonly ConditionalWeakTable<IAsyncDisposable, object> _claimed = new();
    private readonly ShellPageContent? _content;
    private readonly Func<CancellationToken, ValueTask<ShellPageContent>>? _create;

    /// <summary>A supplied ShellPageContent retains its leave callback and lifetime.
    /// A prepared lifetime can be consumed only once. Use a factory to create new lifetimes for repeated openings.</summary>
    public ShellPageRequest(object content, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content is ShellPageContent supplied)
        {
            ValidateContent(supplied.Content);
            _content = title is null ? supplied : supplied with { Title = title };
        }
        else
        {
            ValidateContent(content);
            _content = new ShellPageContent(content, title);
        }
    }

    public ShellPageRequest(Func<CancellationToken, ValueTask<ShellPageContent>> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _create = create;
    }

    public static implicit operator ShellPageRequest(ShellPageContent page) => new(page);

    /// <summary>Reuse and Join may skip creation. When supplying a lifetime, use the factory constructor
    /// with these options. Invalid combinations throw before ownership transfers to AppShell.</summary>
    public PageOptions? Options { get; init; }

    internal void Validate(PageOperation operation)
    {
        Options?.Validate(operation);
        if (_content?.Lifetime is not null && Options is
                { Reuse: not ShellPageReuse.AlwaysPush } or { DuplicatePolicy: ShellPageDuplicatePolicy.Join })
        {
            throw new ArgumentException(FactoryRequired, nameof(Options));
        }
    }

    internal bool TryClaimLifetime() => _content?.Lifetime is not { } lifetime || _claimed.TryAdd(lifetime, _claimed);

    internal bool IsDeferred => _create is not null;

    // Keep only the registration, type or an address identity token. Never retain a direct factory.
    // Raw requests use the application-defined key alone.
    internal object? Destination { get; init; }

    internal ValueTask<ShellPageContent> CreateAsync(CancellationToken cancellationToken) =>
        _create is null ? ValueTask.FromResult(_content!) : _create(cancellationToken);

    internal static void ValidateContent(object content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content is IPageTarget or ShellPageContent or ShellPageRequest)
        {
            throw new ArgumentException(InvalidContent, nameof(content));
        }
    }
}
