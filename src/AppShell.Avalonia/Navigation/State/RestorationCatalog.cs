namespace AppShell.Avalonia.Navigation.State;

using Pages;
using Registration;
using Session;

internal sealed class RestorationCatalog
{
    private const string DuplicateKey = "Multiple page registrations use the restore key '{0}'.";
    private const string MissingKey = "Configure a restore key before registering a target.";
    private readonly Dictionary<string, RestoreRegistration> _targets = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    internal void Register(IReplayTarget target, Func<object?, ShellPageKey>? keySelector = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        var key = target.Persistence?.Key ?? throw new ArgumentException(MissingKey, nameof(target));
        lock (_gate)
        {
            if (_targets.TryGetValue(key, out var previous))
            {
                if (!ReferenceEquals(previous.Target, target))
                {
                    throw new InvalidOperationException(string.Format(DuplicateKey, key));
                }

                // Repeated generated registration must not erase a window's explicit projection.
                if (keySelector is null)
                {
                    return;
                }
            }

            _targets[key] = new RestoreRegistration(target, keySelector);
        }
    }

    internal IReadOnlyDictionary<string, RestoreRegistration> Resolve(NavigationContext context)
    {
        var catalog = new RestorationCatalog();
        lock (_gate)
        {
            foreach (var entry in _targets)
            {
                catalog._targets.Add(entry.Key, entry.Value);
            }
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
