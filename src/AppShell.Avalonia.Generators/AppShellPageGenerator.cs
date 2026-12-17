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
        var pages = PageRegistration.Register(context);
        var forms = OverlayRegistration.Register(context);
        LinkRegistration.Register(context, pages, forms);
    }
}
