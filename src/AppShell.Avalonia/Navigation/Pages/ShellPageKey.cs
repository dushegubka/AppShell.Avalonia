namespace AppShell.Avalonia.Navigation.Pages;

using System.Runtime.CompilerServices;

/// <summary>Identifies a page entry within a section using application-defined value equality.</summary>
public readonly record struct ShellPageKey(object Value)
{
    private readonly object _value = Value;
    private readonly bool _isReferenceFree;

    public object Value
    {
        get => _value;
        init
        {
            _value = value;
            // A replacement may hold references even when the original key did not.
            _isReferenceFree = false;
        }
    }

    private ShellPageKey(object value, bool isReferenceFree)
        : this(value)
    {
        _isReferenceFree = isReferenceFree;
    }

    internal bool CanRetainForReplay =>
        _isReferenceFree || Value is null or string or Guid or Enum or bool or char or byte or sbyte or short or ushort
            or int or uint or long or ulong or float or double or decimal or DateTime or DateTimeOffset or TimeSpan;

    internal static ShellPageKey Create<TKey>(TKey key)
    {
        var isReferenceFree = !RuntimeHelpers.IsReferenceOrContainsReferences<TKey>();
        object? value = key;
        return new ShellPageKey(value ?? throw new ArgumentNullException(nameof(key)), isReferenceFree);
    }

    public bool Equals(ShellPageKey other) => EqualityComparer<object>.Default.Equals(Value, other.Value);

    public override int GetHashCode() => Value?.GetHashCode() ?? 0;
}
