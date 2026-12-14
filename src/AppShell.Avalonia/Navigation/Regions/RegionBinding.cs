namespace AppShell.Avalonia.Navigation.Regions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;

internal static class RegionBinding
{
    internal static void Changed(NavigationPage host, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.OldValue is NavigationRegion previous)
        {
            host.AttachedToVisualTree -= Attached;
            host.DetachedFromVisualTree -= Detached;
            host.RemoveHandler(InputElement.PointerPressedEvent, Interacted);
            host.RemoveHandler(InputElement.GotFocusEvent, Interacted);
            previous.Session.Region?.Disconnect(host);
        }

        if (args.NewValue is NavigationRegion)
        {
            host.AttachedToVisualTree += Attached;
            host.DetachedFromVisualTree += Detached;
            host.AddHandler(InputElement.PointerPressedEvent, Interacted, RoutingStrategies.Tunnel, true);
            host.AddHandler(InputElement.GotFocusEvent, Interacted, RoutingStrategies.Bubble, true);
            if (host.IsAttachedToVisualTree())
            {
                Connect(host);
            }
        }
    }

    private static void Interacted(object? sender, RoutedEventArgs args)
    {
        for (var visual = args.Source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is NavigationPage host && AppShell.GetRegion(host) is { } region)
            {
                if (host == sender)
                {
                    region.Activate();
                }

                return;
            }
        }
    }

    private static void Attached(object? sender, VisualTreeAttachmentEventArgs args) =>
        Connect((NavigationPage)sender!);

    private static void Detached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        var host = (NavigationPage)sender!;
        AppShell.GetRegion(host)?.Session.Region?.Disconnect(host);
    }

    private static void Connect(NavigationPage host)
    {
        if (AppShell.GetRegion(host) is not { } region ||
            host.FindAncestorOfType<AppShell>()?.AttachedSession is not { } parent)
        {
            return;
        }

        Page? owner = null;
        for (var visual = host.GetVisualParent();
             visual is not null && visual is not AppShell;
             visual = visual.GetVisualParent())
        {
            if (visual is NavigationPage navigation && AppShell.GetRegion(navigation) is { } outer)
            {
                parent = outer.Session;
                break;
            }

            if (visual is Page page && page is not NavigationPage)
            {
                owner = page;
            }
        }

        // NavigationPage attaches its content before it updates CurrentPage.
        owner ??= Session.NavigationContext.ActivePageOf(parent.CurrentStack);
        if (owner is not null)
        {
            parent.GetRegions().Connect(region, host, owner);
        }
    }
}
