namespace AppShell.Avalonia.Overlays;

/// <summary>Includes the annotated view in the generated registration for interactive overlays.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AppShellOverlayAttribute<TViewModel> : Attribute
    where TViewModel : class
{
}
