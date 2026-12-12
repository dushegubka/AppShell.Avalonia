namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

internal static class PresentationMount
{
    internal static void OnPresentationContentChanged(Decorator owner, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.OldValue is OverlayPresentation previous)
        {
            owner.AttachedToVisualTree -= OnContentOwnerAttached;
            owner.DetachedFromVisualTree -= OnContentOwnerDetached;
            previous.ReleaseContent(owner);
        }

        if (args.NewValue is OverlayPresentation current)
        {
            owner.AttachedToVisualTree += OnContentOwnerAttached;
            owner.DetachedFromVisualTree += OnContentOwnerDetached;
            if (owner.IsAttachedToVisualTree())
            {
                current.PresentContent(owner);
            }
        }
    }

    private static void OnContentOwnerAttached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Decorator owner)
        {
            AppShellOverlayHost.GetPresentationContent(owner)?.PresentContent(owner);
        }
    }

    private static void OnContentOwnerDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Decorator owner)
        {
            AppShellOverlayHost.GetPresentationContent(owner)?.ReleaseContent(owner);
        }
    }
}
