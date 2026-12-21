namespace AppShell.Avalonia.Navigation.State;

using Registration;
using Session;

internal sealed class RestorationCatalog
{
    private const string DuplicateKey = "Multiple page registrations use the restore key '{0}'.";
    private const string MissingKey = "Configure a restore key before registering a target.";
    private readonly Dictionary<string, IReplayTarget> _targets = new(StringComparer.Ordinal);

    internal void Register(IReplayTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var key = target.Persistence?.Key ?? throw new ArgumentException(MissingKey, nameof(target));
        if (!_targets.TryAdd(key, target) && !ReferenceEquals(_targets[key], target))
        {
            throw new InvalidOperationException(string.Format(DuplicateKey, key));
        }
    }

    internal IReadOnlyDictionary<string, IReplayTarget> Resolve(NavigationContext context)
    {
        var catalog = new RestorationCatalog();
        foreach (var target in _targets.Values)
        {
            catalog.Register(target);
        }

        if (AppShellServiceCollectionExtensions.GetMappings(context) is { } mappings)
        {
            foreach (var mapping in mappings.Values)
            {
                if (mapping.Target is IReplayTarget { Persistence: not null } target)
                {
                    catalog.Register(target);
                }
            }
        }

        return catalog._targets;
    }
}
