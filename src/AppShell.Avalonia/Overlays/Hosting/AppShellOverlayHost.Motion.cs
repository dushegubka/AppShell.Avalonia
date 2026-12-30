namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia;
using global::Avalonia.Animation;

public sealed partial class AppShellOverlayHost
{
    internal OverlayMotion Motion { get; }

    public static readonly StyledProperty<IPageTransition?> DialogTransitionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IPageTransition?>(nameof(DialogTransition));

    /// <summary>Transition for the dialog surface. A null value disables it.</summary>
    public IPageTransition? DialogTransition
    {
        get => GetValue(DialogTransitionProperty);
        set => SetValue(DialogTransitionProperty, value);
    }

    public static readonly StyledProperty<IPageTransition?> PopupTransitionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IPageTransition?>(nameof(PopupTransition));

    /// <summary>Transition for the popup surface. A null value disables it.</summary>
    public IPageTransition? PopupTransition
    {
        get => GetValue(PopupTransitionProperty);
        set => SetValue(PopupTransitionProperty, value);
    }

    public static readonly StyledProperty<IPageTransition?> BottomSheetTransitionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IPageTransition?>(nameof(BottomSheetTransition));

    /// <summary>Transition for the bottom sheet surface. A null value disables it.</summary>
    public IPageTransition? BottomSheetTransition
    {
        get => GetValue(BottomSheetTransitionProperty);
        set => SetValue(BottomSheetTransitionProperty, value);
    }

    public static readonly StyledProperty<IPageTransition?> ToastTransitionProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, IPageTransition?>(nameof(ToastTransition));

    /// <summary>Transition for the toast surface. A null value disables it.</summary>
    public IPageTransition? ToastTransition
    {
        get => GetValue(ToastTransitionProperty);
        set => SetValue(ToastTransitionProperty, value);
    }
}
