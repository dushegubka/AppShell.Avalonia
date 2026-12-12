namespace AppShell.Avalonia.Controls.Sections;

using System.Runtime.CompilerServices;

internal sealed class SectionItemComparer : IEqualityComparer<object>
{
    public new bool Equals(object? left, object? right) => ReferenceEquals(left, right) ||
                                                           left is ValueType && left.Equals(right);

    public int GetHashCode(object item) => item is ValueType ? item.GetHashCode() : RuntimeHelpers.GetHashCode(item);
}
