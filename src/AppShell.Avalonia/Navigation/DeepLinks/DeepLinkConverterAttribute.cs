namespace AppShell.Avalonia.Navigation.DeepLinks;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
public sealed class DeepLinkConverterAttribute<TConverter> : Attribute;
