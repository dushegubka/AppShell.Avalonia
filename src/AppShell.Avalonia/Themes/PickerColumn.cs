namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;

/// <summary>Accounts for the empty rows above and below a centered, non-looping selector.</summary>
internal sealed class PickerColumn : DateTimePickerPanel, IScrollable
{
    protected override Type StyleKeyOverride => typeof(DateTimePickerPanel);

    // ScrollViewer clamps to extent minus viewport. The last selectable offset is instead
    // extent minus one row, because the selected item sits in the middle of the column.
    Size IScrollable.Extent => Extent.WithHeight(Extent.Height + Math.Max(0, Viewport.Height - ItemHeight));

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        RaiseScrollInvalidated(EventArgs.Empty);
    }
}
