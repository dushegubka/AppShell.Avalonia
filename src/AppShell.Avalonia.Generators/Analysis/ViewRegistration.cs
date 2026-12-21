namespace AppShell.Avalonia.Generators.Analysis;

using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using Microsoft.CodeAnalysis;

/// <summary>Analysis result for a single declaration. Symbols and Compilation never enter the aggregate.</summary>
internal sealed class ViewRegistration
{
    internal ViewRegistration(string view, string model, string? name, Location location)
    {
        View = view;
        Model = model;
        Name = name;
        Location = location;
    }

    internal string View { get; }
    internal string Model { get; }
    internal string? Name { get; }
    internal Location Location { get; }
    internal string? RestoreKey { get; set; }
    internal string? Mapping { get; set; }
    internal string? Target { get; set; }
    internal List<Diagnostic> Errors { get; } = [];
    internal List<(LinkPattern Pattern, Location? Location, string Call)> Links { get; } = [];

    internal ViewRegistration Fail(DiagnosticDescriptor descriptor, params object[] args)
    {
        Errors.Add(Diagnostic.Create(descriptor, Location, args));
        return this;
    }
}
