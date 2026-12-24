namespace AppShell.Avalonia.Generators.Analysis;

using System.Collections.Immutable;
using System.Text;
using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using DeepLinks;
using Microsoft.CodeAnalysis;
using Navigation;
using Overlays;

internal sealed class RegistrationCatalog
{
    internal RegistrationCatalog(ImmutableArray<ViewRegistration> pages, ImmutableArray<ViewRegistration> forms)
    {
        var routes = new List<LinkPattern>();
        Pages = Build(pages, false, routes);
        Forms = Build(forms, true, routes);
    }

    internal (string Mappings, string Targets, string Links) Pages { get; }
    internal (string Mappings, string Targets, string Links) Forms { get; }
    internal string Restoration { get; private set; } = string.Empty;
    internal List<Diagnostic> Errors { get; } = [];
    internal List<(ViewRegistration Entry, string TargetsType)> Exports { get; } = [];

    private (string, string, string) Build(ImmutableArray<ViewRegistration> registrations, bool forms,
        List<LinkPattern> routes)
    {
        var mappings = new StringBuilder();
        var targets = new StringBuilder();
        var restoreKeys = new HashSet<string>(StringComparer.Ordinal);
        var restore = new StringBuilder();
        var links = new StringBuilder();
        var entries = registrations.GroupBy(item => item.View, StringComparer.Ordinal)
            .Select(group => group.First()).OrderBy(item => item.View, StringComparer.Ordinal).ToArray();
        var duplicates = forms
            ? null
            : new HashSet<string>(entries.Where(item => item.Mapping is not null)
                .GroupBy(item => item.ViewModel, StringComparer.Ordinal).Where(group => group.Count() > 1)
                .Select(group => group.Key), StringComparer.Ordinal);
        var targetsType = forms ? OverlayRegistration.OverlayTargetsType : PageRegistration.TargetsTypeName;
        var names = new HashSet<string>(StringComparer.Ordinal) { targetsType };
        foreach (var item in entries)
        {
            Errors.AddRange(item.Errors);
            if (item.Mapping is null || item.Name is null)
            {
                continue;
            }

            if (duplicates?.Contains(item.ViewModel) == true)
            {
                Errors.Add(Diagnostic.Create(PageRegistration.DuplicateMapping, item.Location, item.ViewModel));
                continue;
            }

            if (!names.Add(item.Name))
            {
                var error = forms ? OverlayRegistration.DuplicateTarget : PageRegistration.DuplicateTarget;
                Errors.Add(Diagnostic.Create(error, item.Location, item.Name));
                continue;
            }

            if (item.RestoreKey is { } key)
            {
                if (!restoreKeys.Add(key))
                {
                    Errors.Add(Diagnostic.Create(PageRestoration.Duplicate, item.Location, key));
                }

                restore.AppendLine($"session.RegisterForRestore(AppShellPages.{item.Name});");
            }

            mappings.AppendLine(item.Mapping);
            targets.AppendLine(item.Target);
            if (item.Export is not null)
            {
                Exports.Add((item, targetsType));
            }

            foreach (var link in item.Links)
            {
                if (routes.FirstOrDefault(other => link.Pattern.Conflicts(other, false)) is { } conflict)
                {
                    Errors.Add(Diagnostic.Create(LinkDiagnostics.Conflict, link.Location, link.Pattern.Text,
                        conflict.Text));
                    continue;
                }

                routes.Add(link.Pattern);
                links.AppendLine(link.Call);
            }
        }

        if (restore.Length > 0)
        {
            Restoration = restore.ToString();
        }

        return (mappings.ToString(), targets.ToString(), links.ToString());
    }
}
