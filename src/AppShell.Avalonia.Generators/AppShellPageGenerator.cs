namespace AppShell.Avalonia.Generators;

using DeepLinks;
using Navigation;
using Overlays;
using Microsoft.CodeAnalysis;

[Generator(LanguageNames.CSharp)]
public sealed class AppShellPageGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        LinkRegistration.Register(context);
        PageRegistration.Register(context);
        OverlayRegistration.Register(context);
    }
}
