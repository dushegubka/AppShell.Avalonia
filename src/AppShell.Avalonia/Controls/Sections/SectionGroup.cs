namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;

/// <summary>A reusable menu heading. Each shell owns its own selection and expansion state.</summary>
public sealed class SectionGroup : AvaloniaObject
{
    private const string Cycle = "A section group cannot be its own ancestor.";

    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<SectionGroup, object?>(nameof(Header));

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<SectionGroup, object?>(nameof(Icon));

    public static readonly StyledProperty<object?> BadgeProperty =
        AvaloniaProperty.Register<SectionGroup, object?>(nameof(Badge));

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<SectionGroup, bool>(nameof(IsEnabled), true);

    public static readonly StyledProperty<SectionGroup?> ParentProperty =
        AvaloniaProperty.Register<SectionGroup, SectionGroup?>(nameof(Parent), coerce: ValidateParent);

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public object? Badge
    {
        get => GetValue(BadgeProperty);
        set => SetValue(BadgeProperty, value);
    }

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    /// <summary>Optional containing group. Cycles are rejected before the hierarchy changes.</summary>
    public SectionGroup? Parent
    {
        get => GetValue(ParentProperty);
        set => SetValue(ParentProperty, value);
    }

    private static SectionGroup? ValidateParent(AvaloniaObject owner, SectionGroup? parent)
    {
        for (var current = parent; current is not null; current = current.Parent)
        {
            if (ReferenceEquals(current, owner))
            {
                throw new ArgumentException(Cycle, nameof(parent));
            }
        }

        return parent;
    }
}
