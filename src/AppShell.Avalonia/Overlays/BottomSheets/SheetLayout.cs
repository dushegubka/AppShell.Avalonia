namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class SheetLayout
{
    private readonly AppShellOverlayHost _host;
    private readonly DrawerPage _drawer;
    private SheetPartTemplate? _body;
    private SheetPartTemplate? _header;
    private SheetPartTemplate? _footer;
    private bool _pending;

    internal SheetLayout(AppShellOverlayHost host, DrawerPage drawer)
    {
        _host = host;
        _drawer = drawer;
        InstallTemplates();
    }

    private bool AutoSize => _host.BottomSheetSizing == BottomSheetSizing.Content &&
                             _host.BottomSheet is { Detents: null };

    private double HeightLimit => _drawer.Bounds.Height > 0
        ? Math.Min(_host.MaxBottomSheetHeight, _drawer.Bounds.Height)
        : _host.MaxBottomSheetHeight;

    private double HeaderAndFooterHeight => (_header?.Height ?? 0) + (_footer?.Height ?? 0);

    internal void InstallTemplates()
    {
        Install(ref _body, DrawerPage.DrawerTemplateProperty);
        Install(ref _header, DrawerPage.DrawerHeaderTemplateProperty, _drawer.DrawerHeader is not null);
        Install(ref _footer, DrawerPage.DrawerFooterTemplateProperty, _drawer.DrawerFooter is not null);
        Refresh();
    }

    private void Install(ref SheetPartTemplate? part, StyledProperty<IDataTemplate?> property, bool enabled = true)
    {
        if (!enabled)
        {
            var previous = part;
            part = null;
            previous?.Restore();
            return;
        }

        if (part is not null && ReferenceEquals(_drawer.GetValue(property), part))
        {
            return;
        }

        part?.Clear();
        part = new SheetPartTemplate(_drawer, property, this);
        _drawer.SetCurrentValue(property, part);
    }

    internal void Refresh()
    {
        var auto = AutoSize;
        var limit = HeightLimit;
        _header?.Update(auto, limit);
        _footer?.Update(auto, limit);
        _body?.Update(auto, Math.Max(0, limit - HeaderAndFooterHeight));
        if (auto)
        {
            ScheduleHeight();
        }
    }

    internal void ClearBody() => _body?.Clear();

    internal void Disconnect()
    {
        _body?.Restore();
        _header?.Restore();
        _footer?.Restore();
    }

    internal void ScheduleHeight()
    {
        if (!_pending)
        {
            _pending = true;
            Dispatcher.UIThread.Post(ApplyHeight, DispatcherPriority.Loaded);
        }
    }

    private void ApplyHeight()
    {
        _pending = false;
        if (!AutoSize || _drawer.Bounds.Height <= 0 || !ReferenceEquals(_drawer, _host.Drawer.BottomSheetDrawer) ||
            _body is null || !_body.IsMeasuredFor(_host.BottomSheet))
        {
            return;
        }

        var limit = HeightLimit;
        var reserved = HeaderAndFooterHeight;
        _body.Update(true, Math.Max(0, limit - reserved));
        _host.Resize.SetSheetLength(_drawer, Math.Min(limit, _body.Height + reserved));
    }
}
