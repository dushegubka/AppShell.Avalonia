namespace AppShell.Avalonia.Navigation.Links;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
public sealed class DeepLinkConverterAttribute<TConverter> : Attribute;
