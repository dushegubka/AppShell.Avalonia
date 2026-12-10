namespace AppShell.Avalonia.Navigation;

/// <summary>Includes the annotated page in the generated AppShell registration for the specified ViewModel.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AppShellPageAttribute<TViewModel> : Attribute
    where TViewModel : class
{
}
