namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Sections;

public sealed record PageOptions
{
    private const string ReplacementReuse =
        "Reuse is only supported when pushing a page. Remove Reuse from replacement options.";

    private const string ReuseWithResult = "A page opened with a result context must have its own navigation entry.";
    private const string MissingReuseKey = "Page reuse requires a key with a non-null value.";
    private const string MissingDuplicateKey = "A page duplicate policy requires a key with a non-null value.";

    // Validate before a region can wait for its host or resolve the destination.
    internal void Validate(PageOperation operation = PageOperation.Push, bool withResult = false)
    {
        if (Reuse != ShellPageReuse.AlwaysPush)
        {
            if (!Enum.IsDefined(Reuse))
            {
                throw new ArgumentOutOfRangeException(nameof(Reuse));
            }

            if (withResult || operation != PageOperation.Push)
            {
                throw new ArgumentException(withResult ? ReuseWithResult : ReplacementReuse, nameof(Reuse));
            }

            if (Key?.Value is null)
            {
                throw new ArgumentException(MissingReuseKey, nameof(Key));
            }
        }

        if (DuplicatePolicy != ShellPageDuplicatePolicy.Allow)
        {
            if (!Enum.IsDefined(DuplicatePolicy))
            {
                throw new ArgumentOutOfRangeException(nameof(DuplicatePolicy));
            }

            if ((LinkRequestKey ?? Key)?.Value is null)
            {
                throw new ArgumentException(MissingDuplicateKey, nameof(Key));
            }
        }
    }

    /// <summary>Reuse the matching page, returning to it if it is further down the stack.</summary>
    /// <remarks>Forward retains strings and common scalar values. For a composite value key,
    /// call the typed overload before boxing the key. Other keys are held weakly by Forward.</remarks>
    public static PageOptions ReuseExisting(object key) => ReuseExisting<object>(key);

    /// <summary>Reuse the matching page, returning to it if it is further down the stack.</summary>
    /// <remarks>Forward retains value keys that have no managed references, including numeric
    /// tuples and structs with only value data. Strings and common scalar values are also
    /// retained. Other keys are held weakly and may be collected before Forward.</remarks>
    public static PageOptions ReuseExisting<TKey>(TKey key) => new()
    {
        Key = ShellPageKey.Create(key),
        Reuse = ShellPageReuse.PopToExisting
    };

    /// <summary>Share a pending opening with the same key. Completed pages are not reused.</summary>
    public static PageOptions JoinDuplicates(object key) => new()
    {
        Key = new ShellPageKey(key ?? throw new ArgumentNullException(nameof(key))),
        DuplicatePolicy = ShellPageDuplicatePolicy.Join
    };

    public ShellSectionId? Section { get; init; }

    /// <summary>Give a successful opening priority for Back and reveal its available declarative panes.
    /// Set to false for background changes that should leave the current layout untouched.</summary>
    public bool ActivateRegion { get; init; } = true;

    /// <summary>Shares a lifetime across explicitly grouped pages of one shell session.</summary>
    public ShellPageGroup? Group { get; init; }

    /// <summary>Returns to the originating section on Back from the destination root after a successful cross-section opening.</summary>
    public bool ReturnToPreviousSectionOnBack { get; init; }

    /// <summary>Scoped to the stack and page group. Mapped targets match by registration, direct targets
    /// by address instance and direct page or templated ViewModel openings by their requested type.
    /// For raw ShellPageRequest content, include the destination in the application key.</summary>
    public ShellPageKey? Key { get; init; }

    /// <summary>Reuse applies only to a push without a result. Replacement and result operations
    /// reject any value other than AlwaysPush with an ArgumentException.</summary>
    public ShellPageReuse Reuse { get; init; }

    /// <summary>
    /// Controls overlapping openings with the same Key. Non-default policies require a stable key
    /// identifying the destination and its input. Reuse applies separately once the request runs.
    /// </summary>
    public ShellPageDuplicatePolicy DuplicatePolicy { get; init; }

    public ShellPageTransitions? Transitions { get; init; }

    internal ShellPageKey? LinkRequestKey { get; init; }
}
