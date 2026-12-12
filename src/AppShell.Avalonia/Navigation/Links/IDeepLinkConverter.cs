namespace AppShell.Avalonia.Navigation.Links;

public interface IDeepLinkConverter<T>
{
    static abstract bool TryParse(string text, out T value);
    static abstract string Format(T value);
}
