namespace AppShell.Avalonia.Generators;

using Navigation;
using Overlays;
using Microsoft.CodeAnalysis;

[Generator(LanguageNames.CSharp)]
public sealed class AppShellPageGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        PageRegistration.Register(context);
        OverlayRegistration.Register(context);
    }
}
