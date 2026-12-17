namespace AppShell.Avalonia.Navigation.Registration;

/// <summary>Includes the annotated page in the generated AppShell registration for the specified ViewModel.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AppShellPageAttribute<TViewModel> : Attribute
    where TViewModel : class
{
    /// <summary>Optional C# member name in AppShellPages. URI names are configured separately.</summary>
    public string? Name { get; set; }
}
