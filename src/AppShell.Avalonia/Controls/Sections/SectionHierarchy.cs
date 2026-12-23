namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;

/// <summary>Projects the flat section source in first-occurrence order. No page is moved into the tree.</summary>
internal sealed class SectionHierarchy
{
    private readonly AppShell _shell;
    private Dictionary<SectionGroup, NavigationNode> _groups = [];
    private readonly Dictionary<ShellSection, NavigationNode> _leaves = [];
    private readonly List<NavigationNode> _parents = [];
    private NavigationNode? _active;

    internal SectionHierarchy(AppShell shell)
    {
        _shell = shell;
    }

    internal bool HasGroups => _groups.Count != 0;
    internal IReadOnlyList<NavigationNode> Roots { get; private set; } = [];

    internal NavigationNode[] OrderedLeaves()
    {
        var source = _shell.NavigationItems;
        var result = new NavigationNode[source.Count];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = _leaves[source[index].Section];
        }

        return result;
    }

    internal void Disconnect()
    {
        foreach (var group in _groups.Keys)
        {
            group.PropertyChanged -= OnGroupChanged;
        }
    }

    internal void Rebuild(bool observe)
    {
        Disconnect();
        var previous = _groups;
        _groups = [];
        _leaves.Clear();
        _parents.Clear();
        var roots = new List<NavigationNode>();
        var path = new Stack<SectionGroup>();
        foreach (var entry in _shell.NavigationItems)
        {
            NavigationNode? parent = null;
            for (var group = entry.Section.Group; group is not null; group = group.Parent)
            {
                if (_groups.TryGetValue(group, out parent))
                {
                    break;
                }

                path.Push(group);
            }

            while (path.TryPop(out var group))
            {
                var node = new NavigationNode(parent, group);
                if (previous.TryGetValue(group, out var old))
                {
                    node.IsExpanded = old.IsExpanded;
                }

                Add(parent, node);
                _groups.Add(group, node);
                _parents.Add(node);
                if (observe)
                {
                    group.PropertyChanged += OnGroupChanged;
                }

                parent = node;
            }

            var leaf = new NavigationNode(parent, entry);
            Add(parent, leaf);
            _leaves.TryAdd(entry.Section, leaf);
        }

        Roots = roots.AsReadOnly();
        UpdateAvailability();
        var selected = _shell.SelectedSection;
        var current = selected is null ? null : _leaves.GetValueOrDefault(selected);
        var reveal = !SamePath(_active, current);
        _active = null;
        Select(selected, reveal);

        void Add(NavigationNode? parent, NavigationNode node)
        {
            if (parent is null)
            {
                roots.Add(node);
            }
            else
            {
                parent.Add(node);
            }
        }
    }

    private static bool SamePath(NavigationNode? left, NavigationNode? right)
    {
        while (left is not null && right is not null)
        {
            if (left.Section != right.Section || left.Group != right.Group)
            {
                return false;
            }

            left = left.Parent;
            right = right.Parent;
        }

        return left == right;
    }

    internal void Select(ShellSection? section, bool reveal = true)
    {
        for (var old = _active; old is not null; old = old.Parent)
        {
            old.IsActive = false;
        }

        _active = section is null ? null : _leaves.GetValueOrDefault(section);
        for (var node = _active; node is not null; node = node.Parent)
        {
            node.IsActive = true;
            if (reveal && node.Group is not null)
            {
                node.IsExpanded = true;
            }
        }
    }

    internal void UpdateAvailability()
    {
        foreach (var (section, node) in _leaves)
        {
            node.IsEnabled = section.IsAvailable;
        }

        // Every parent precedes its children in the projection.
        for (var i = _parents.Count - 1; i >= 0; i--)
        {
            var node = _parents[i];
            node.IsEnabled = node.HasEnabledChild;
        }
    }

    private void OnGroupChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == SectionGroup.ParentProperty)
        {
            _shell.RefreshGroups();
        }
        else if (change.Property == SectionGroup.IsEnabledProperty)
        {
            _shell.RefreshGroupAvailability();
        }
    }
}
