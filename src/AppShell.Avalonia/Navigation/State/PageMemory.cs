namespace AppShell.Avalonia.Navigation.State;

using System.Runtime.CompilerServices;
using Pages;
using global::Avalonia.Controls;

/// <summary>Entries are weakly keyed by the actual page. Only the replay data can outlive a page.</summary>
internal sealed class PageMemory
{
    private readonly ConditionalWeakTable<Page, RememberedPage> _pages = new();

    private static readonly RememberedPage _dynamicRoot = new(null, null);

    internal void Remember(Page page, RememberedPage? registration, PageOptions? options, bool root)
    {
        if (registration?.Replay is not { } replay)
        {
            if (root)
            {
                _pages.AddOrUpdate(page, _dynamicRoot);
            }
            else
            {
                _pages.Remove(page);
            }

            return;
        }

        if (options is { Key: not null } or { ActivateRegion: false } or { Group: not null })
        {
            var key = options.Key?.Value;
            // Even boxed structs can wrap controls, e.g. a tuple containing a live page.
            var weakKey = key is null or string or Guid or Enum or bool or char or byte or sbyte or short or ushort
                or int or uint or long or ulong or float or double or decimal or DateTime or DateTimeOffset or TimeSpan
                ? null
                : new WeakReference<object>(key);
            var next = new PageOptions
            {
                Key = weakKey is null ? options.Key : null,
                ActivateRegion = options.ActivateRegion
            };
            registration = registration with
            {
                Replay = replay with { ForwardOptions = next, Group = options.Group?.Replay, WeakKey = weakKey }
            };
        }

        _pages.AddOrUpdate(page, registration);
    }

    internal bool IsDynamic(Page page) => _pages.TryGetValue(page, out _);

    internal PageReplay? Get(Page page) => _pages.TryGetValue(page, out var entry) ? entry.Replay : null;

    internal object GetModel(Page page) =>
        _pages.TryGetValue(page, out var entry) && entry.Model is { } model
            ? model
            : page.DataContext ?? throw new InvalidOperationException(MissingModel);

    private const string MissingModel = "A page with restorable state must have a model.";
}
