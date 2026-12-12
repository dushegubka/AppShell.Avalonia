namespace AppShell.Avalonia.Generators.Navigation;

using Microsoft.CodeAnalysis;

internal sealed class PageCandidate
{
    public PageCandidate(INamedTypeSymbol page, ITypeSymbol model, Compilation compilation, Location location)
    {
        Page = page;
        Model = model;
        Compilation = compilation;
        Location = location;
    }

    public INamedTypeSymbol Page { get; }
    public ITypeSymbol Model { get; }
    public Compilation Compilation { get; }
    public Location Location { get; }
}
