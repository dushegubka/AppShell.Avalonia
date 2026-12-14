namespace AppShell.Avalonia.Generators;

using DeepLinks;
using Emission;
using Navigation;
using Overlays;
using Microsoft.CodeAnalysis;

[Generator(LanguageNames.CSharp)]
public sealed class AppShellPageGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        ApplicationRegistration.Register(context);
        LinkRegistration.Register(context);
        PageRegistration.Register(context);
        OverlayRegistration.Register(context);
    }
}
