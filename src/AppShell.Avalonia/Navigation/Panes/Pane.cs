namespace AppShell.Avalonia.Navigation.Panes;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

/// <summary>Declares adaptive panes on direct children of an Avalonia panel.
/// One child is primary. A companion is shared when its parent's width reaches MinSharedWidth.
/// A Grid can reserve one column per pane. Other panels keep their own layout.</summary>
public sealed class Pane : AvaloniaObject
{
    private Pane()
    {
    }

    public static readonly AttachedProperty<bool> IsPrimaryProperty =
        AvaloniaProperty.RegisterAttached<Pane, Control, bool>("IsPrimary");

    public static readonly AttachedProperty<double?> MinSharedWidthProperty =
        AvaloniaProperty.RegisterAttached<Pane, Control, double?>("MinSharedWidth",
            validate: value => value is null || value >= 0 && double.IsFinite(value.Value));

    public static readonly AttachedProperty<bool> IsAvailableProperty =
        AvaloniaProperty.RegisterAttached<Pane, Control, bool>("IsAvailable", true);

    public static readonly AttachedProperty<object?> SelectOnChangeProperty =
        AvaloniaProperty.RegisterAttached<Pane, Control, object?>("SelectOnChange");

    public static readonly AttachedProperty<IPaneState?> StateProperty =
        AvaloniaProperty.RegisterAttached<Pane, Control, IPaneState?>("State");

    public static readonly AttachedProperty<IPaneGroupState?> GroupProperty =
        AvaloniaProperty.RegisterAttached<Pane, Panel, IPaneGroupState?>("Group");

    static Pane()
    {
        IsPrimaryProperty.Changed.AddClassHandler<Control>(DefinitionChanged);
        MinSharedWidthProperty.Changed.AddClassHandler<Control>(DefinitionChanged);
        IsAvailableProperty.Changed.AddClassHandler<Control>(AvailabilityChanged);
        SelectOnChangeProperty.Changed.AddClassHandler<Control>(SelectionChanged);
    }

    public static bool GetIsPrimary(Control child) => child.GetValue(IsPrimaryProperty);
    public static void SetIsPrimary(Control child, bool value) => child.SetValue(IsPrimaryProperty, value);

    public static double? GetMinSharedWidth(Control child) => child.GetValue(MinSharedWidthProperty);
    public static void SetMinSharedWidth(Control child, double? value) => child.SetValue(MinSharedWidthProperty, value);

    public static bool GetIsAvailable(Control child) => child.GetValue(IsAvailableProperty);
    public static void SetIsAvailable(Control child, bool value) => child.SetValue(IsAvailableProperty, value);

    /// <summary>A new non-null value, including initial binding, selects the available pane.
    /// Returning via Back leaves the key untouched. Refreshing the same key does not reopen the pane.</summary>
    public static object? GetSelectOnChange(Control child) => child.GetValue(SelectOnChangeProperty);

    public static void SetSelectOnChange(Control child, object? value) => child.SetValue(SelectOnChangeProperty, value);

    /// <summary>Selection command and observable state for the declared child.</summary>
    public static IPaneState? GetState(Control child) => child.GetValue(StateProperty);

    /// <summary>Panel-owned group. Bind BackCommand to AppShell.BackHandler. Only manually created groups accept Add or Resize.</summary>
    public static IPaneGroupState? GetGroup(Panel host) => host.GetValue(GroupProperty);

    private static void DefinitionChanged(Control child, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == MinSharedWidthProperty && args.OldValue is double && args.NewValue is double width &&
            GetState(child) is NavigationPane current)
        {
            current.SetThreshold(width);
            return;
        }

        child.PropertyChanged -= ChildChanged;
        if (child.Parent is Panel previous)
        {
            PaneHost.Unregister(previous, child);
        }

        if (GetIsPrimary(child) || GetMinSharedWidth(child) is not null)
        {
            child.PropertyChanged += ChildChanged;
            if (child.Parent is Panel host)
            {
                PaneHost.Register(host, child);
            }
        }
    }

    private static void ChildChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not Control child)
        {
            return;
        }

        if (args.Property == Visual.IsVisibleProperty && GetState(child) is { } state &&
            child.IsVisible != state.IsVisible && child.Parent is Panel panel)
        {
            if (child.IsVisible && child.IsAttachedToVisualTree())
            {
                PaneColumn.Refresh(child);
            }

            (GetGroup(panel) as PaneGroup)?.Update();
        }

        if (args.Property != StyledElement.ParentProperty)
        {
            return;
        }

        if (args.OldValue is Panel previous)
        {
            PaneHost.Unregister(previous, child);
        }

        if (args.NewValue is Panel host)
        {
            PaneHost.Register(host, child);
        }
    }

    private static void AvailabilityChanged(Control child, AvaloniaPropertyChangedEventArgs args)
    {
        if (GetState(child) is NavigationPane pane)
        {
            pane.SetAvailable(GetIsAvailable(child));
        }
    }

    private static void SelectionChanged(Control child, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.NewValue is not null)
        {
            GetState(child)?.Select();
        }
    }
}
