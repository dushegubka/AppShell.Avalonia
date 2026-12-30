namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Layout;

internal enum DrawerAxis
{
    None,
    Width,
    Height
}

/// <summary>Each template part owns its transitions so windows can change motion independently.</summary>
internal sealed class DrawerLayoutMotion
{
    public static readonly AttachedProperty<DrawerAxis> AxisProperty =
        AvaloniaProperty.RegisterAttached<Control, DrawerAxis>("Axis", typeof(DrawerLayoutMotion));

    private static readonly AttachedProperty<IDisposable?> _animationProperty =
        AvaloniaProperty.RegisterAttached<Control, IDisposable?>("Animation", typeof(DrawerLayoutMotion));

    static DrawerLayoutMotion()
    {
        AxisProperty.Changed.AddClassHandler<Control>(static (control, _) =>
        {
            control.ResourcesChanged -= Update;
            if (GetAxis(control) != DrawerAxis.None)
            {
                control.ResourcesChanged += Update;
            }

            Refresh(control);
        });
    }

    public static DrawerAxis GetAxis(Control control) => control.GetValue(AxisProperty);
    public static void SetAxis(Control control, DrawerAxis value) => control.SetValue(AxisProperty, value);

    private static void Update(object? sender, ResourcesChangedEventArgs e) => Refresh((Control)sender!);

    private static void Refresh(Control control)
    {
        var axis = GetAxis(control);
        var rail = axis == DrawerAxis.Width;
        var duration = DrawerMotion.Duration(control, rail ? "AppShell.RailTransitionDuration" : null);
        var easing = control.FindResource("AppShell.Motion.Easing") as Easing;
        if (axis != DrawerAxis.None && duration > TimeSpan.Zero)
        {
            var property = rail ? Layoutable.WidthProperty : Layoutable.HeightProperty;
            if (control.Transitions is [DoubleTransition current] && current.Property == property &&
                current.Duration == duration && current.Easing == (easing ?? (rail ? _rail : _height)))
            {
                return;
            }

            var transition = new DoubleTransition
            {
                Property = property,
                Duration = duration,
                Easing = easing ?? (rail ? _rail : _height)
            };
            control.GetValue(_animationProperty)?.Dispose();
            control.SetValue(_animationProperty, control.SetValue(Animatable.TransitionsProperty,
                new Transitions { transition }, BindingPriority.Template));
        }
        else
        {
            control.GetValue(_animationProperty)?.Dispose();
            control.ClearValue(_animationProperty);
        }
    }

    private static readonly Easing _rail = new CubicEaseOut();
    private static readonly Easing _height = new LinearEasing();
}
