namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

internal sealed class LinkSegment
{
    internal LinkSegment(string value, bool parameter = false, LinkConstraint constraint = LinkConstraint.None,
        bool optional = false, bool tail = false)
    {
        Value = value;
        Parameter = parameter;
        Constraint = constraint;
        Optional = optional;
        Tail = tail;
    }

    internal string Value { get; }
    internal bool Parameter { get; }
    internal LinkConstraint Constraint { get; }
    internal bool Optional { get; }
    internal bool Tail { get; }
    internal int Priority => !Parameter ? 4 : Tail ? 0 : Constraint != LinkConstraint.None ? 3 : Optional ? 1 : 2;
}
