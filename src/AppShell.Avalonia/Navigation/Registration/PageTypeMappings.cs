namespace AppShell.Avalonia.Navigation.Registration;

using Contracts;
using global::Avalonia.Logging;
using Microsoft.Extensions.DependencyInjection;

internal sealed class PageTypeMappings
{
    private const string AmbiguousPage =
        "Page type '{PageType}' has multiple registrations. Open it through its page target or ViewModel type.";

    private const string PageRequiresInput =
        "Page type '{PageType}' requires navigation input. Open it through its typed page target.";

    private readonly Dictionary<Type, AppShellPageMapping[]> _mappings = new();

    internal PageTypeMappings(IServiceCollection services, IEnumerable<AppShellPageMapping> mappings)
    {
        var byPageType = mappings.ToLookup(static mapping => mapping.PageType);

        // DI resolves the last unkeyed descriptor. Use AppShell metadata only if that descriptor came from a mapping.
        for (var index = services.Count - 1; index >= 0; index--)
        {
            var service = services[index];
            var pageType = service.ServiceType;
            if (service.IsKeyedService || !byPageType.Contains(pageType) || _mappings.ContainsKey(pageType))
            {
                continue;
            }

            var candidates = byPageType[pageType].ToArray();
            _mappings.Add(pageType, candidates.Any(mapping => ReferenceEquals(mapping.DefaultPageService, service))
                ? candidates
                : []);
        }
    }

    internal NavigationResult Select(Type pageType, object logSource, out AppShellPageMapping? mapping)
    {
        mapping = null;
        if (!_mappings.TryGetValue(pageType, out var candidates))
        {
            return NavigationResult.Completed;
        }

        var requiresInput = false;
        foreach (var candidate in candidates)
        {
            if (candidate.Target is not null and not ShellPageTarget)
            {
                requiresInput = true;
                continue;
            }

            if (mapping is not null)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(logSource, AmbiguousPage, pageType);
                return NavigationResult.Rejected;
            }

            mapping = candidate;
        }

        if (mapping is null && requiresInput)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(logSource, PageRequiresInput, pageType);
            return NavigationResult.InputRequired;
        }

        return NavigationResult.Completed;
    }
}
