namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

public sealed partial class AppShellOverlayHost
{
    public static readonly StyledProperty<BottomSheetSizing> BottomSheetSizingProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, BottomSheetSizing>(nameof(BottomSheetSizing));

    public static readonly StyledProperty<double> MaxBottomSheetHeightProperty =
        AvaloniaProperty.Register<AppShellOverlayHost, double>(nameof(MaxBottomSheetHeight), double.PositiveInfinity,
            validate: static height => height > 0);

    public BottomSheetSizing BottomSheetSizing
    {
        get => GetValue(BottomSheetSizingProperty);
        set => SetValue(BottomSheetSizingProperty, value);
    }

    public double MaxBottomSheetHeight
    {
        get => GetValue(MaxBottomSheetHeightProperty);
        set => SetValue(MaxBottomSheetHeightProperty, value);
    }

    private void RefreshSheetMeasure()
    {
        if (_bottomSheetDrawer is not { } drawer || BottomSheet is not { Detents: null })
        {
            return;
        }

        if (BottomSheetSizing == BottomSheetSizing.Fixed)
        {
            ClearSheetDetent();
        }

        drawer.GetVisualDescendants().OfType<BottomSheetMeasure>().FirstOrDefault()?.InvalidateMeasure();
    }

    internal void ApplyMeasuredHeight(DrawerPage drawer, OverlayPresentation sheet, double height)
    {
        if (BottomSheetSizing == BottomSheetSizing.Content && ReferenceEquals(drawer, _bottomSheetDrawer) &&
            ReferenceEquals(sheet, BottomSheet) && sheet.Detents is null && height > 0 && drawer.Bounds.Height > 0)
        {
            SetSheetLength(drawer, Math.Min(height, Math.Min(MaxBottomSheetHeight, drawer.Bounds.Height)));
        }
    }
}
