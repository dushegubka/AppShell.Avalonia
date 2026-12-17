namespace AppShell.Avalonia.Generators.Navigation;

using Microsoft.CodeAnalysis;
using Emission;

internal sealed class PageCandidate
{
    public PageCandidate(INamedTypeSymbol page, ITypeSymbol model, Compilation compilation, Location location)
    {
        Page = page;
        TargetName = GeneratedSource.TargetName(page, compilation, PageRegistration.PageAttribute, "Page");
        Model = model;
        Compilation = compilation;
        Location = location;
    }

    public string? TargetName { get; }
    public INamedTypeSymbol Page { get; }
    public ITypeSymbol Model { get; }
    public Compilation Compilation { get; }
    public Location Location { get; }
}
