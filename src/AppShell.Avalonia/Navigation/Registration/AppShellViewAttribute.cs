namespace AppShell.Avalonia.Navigation.Registration;

/// <summary>Map the exact runtime type of an existing model to this control in the generated
/// AppShellViews data template. Add one instance of the template to the desired DataTemplates collection.</summary>
/// <remarks>The view has a public parameterless constructor or accepts the model as its only argument.
/// If both exist, the model constructor wins. Other overloads are ignored.
/// No service provider is used. Each model can have one such mapping in an assembly.</remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AppShellViewAttribute<TViewModel> : Attribute where TViewModel : class;
