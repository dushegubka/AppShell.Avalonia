namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Data;

/// <summary>A shell-local group or section in <see cref="AppShell.NavigationTree"/>.</summary>
public sealed class NavigationNode : AvaloniaObject
{
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<NavigationNode, bool>(nameof(IsExpanded), defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<NavigationNode, bool> IsActiveProperty =
        AvaloniaProperty.RegisterDirect<NavigationNode, bool>(nameof(IsActive), node => node.IsActive);

    public static readonly DirectProperty<NavigationNode, bool> IsEnabledProperty =
        AvaloniaProperty.RegisterDirect<NavigationNode, bool>(nameof(IsEnabled), node => node.IsEnabled);

    private bool _active;
    private bool _enabled;
    private readonly List<NavigationNode>? _children;

    internal NavigationNode(NavigationNode? parent, SectionGroup group)
    {
        Parent = parent;
        Group = group;
        _children = [];
        Children = _children.AsReadOnly();
    }

    internal NavigationNode(NavigationNode? parent, ShellNavigationItem entry)
    {
        Parent = parent;
        Entry = entry;
        Children = [];
    }

    internal ShellNavigationItem? Entry { get; }
    internal NavigationNode? Parent { get; }
    internal void Add(NavigationNode child) => _children!.Add(child);
    internal bool HasEnabledChild => _children?.Exists(static child => child.IsEnabled) == true;

    /// <summary>Pass this original source item to AppShell.SelectItemCommand for a leaf.</summary>
    public object? Item => Entry?.Item;

    public ShellSection? Section => Entry?.Section;
    public SectionGroup? Group { get; }
    public IReadOnlyList<NavigationNode> Children { get; }

    /// <summary>True for the committed section and every group on its path.</summary>
    public bool IsActive
    {
        get => _active;
        internal set => SetAndRaise(IsActiveProperty, ref _active, value);
    }

    /// <summary>Groups are available when at least one descendant can be selected.</summary>
    public bool IsEnabled
    {
        get => _enabled;
        internal set => SetAndRaise(IsEnabledProperty, ref _enabled, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }
}
