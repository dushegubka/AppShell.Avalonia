namespace AppShell.Avalonia.Navigation.DeepLinks;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
public sealed class DeepLinkParameterAttribute : Attribute
{
    public DeepLinkParameterAttribute(string name)
    {
        Name = name;
    }

    public string Name { get; }
}
