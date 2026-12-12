namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;

internal sealed class SheetPartTemplate : IDataTemplate
{
    private readonly DrawerPage _drawer;
    private readonly StyledProperty<IDataTemplate?> _property;
    private readonly SheetLayout _layout;
    private readonly IDataTemplate? _template;
    private ContentPresenter? _presenter;
    private RowDefinition? _row;

    internal SheetPartTemplate(DrawerPage drawer, StyledProperty<IDataTemplate?> property, SheetLayout layout)
    {
        _drawer = drawer;
        _property = property;
        _layout = layout;
        _template = drawer.GetValue(property);
    }

    internal double Height => _presenter?.DesiredSize.Height ?? 0;

    internal bool IsMeasuredFor(object? content) =>
        _presenter is { IsMeasureValid: true } && ReferenceEquals(_presenter.Content, content);

    public bool Match(object? data) => data is not null;

    public Control? Build(object? data)
    {
        Clear();
        if (data is null)
        {
            return null;
        }

        _row = new RowDefinition();
        _presenter = new ContentPresenter { Content = data, ContentTemplate = _template };
        _presenter.SizeChanged += OnSizeChanged;
        var grid = new Grid { RowDefinitions = { _row }, Children = { _presenter } };
        _layout.Refresh();
        return grid;
    }

    internal void Update(bool auto, double limit)
    {
        if (_presenter is null || _row is null)
        {
            return;
        }

        // An Auto row allows DesiredSize to outgrow the drawer's current animated height.
        _row.Height = auto ? GridLength.Auto : GridLength.Star;
        _presenter.MaxHeight = auto ? limit : double.PositiveInfinity;
    }

    internal void Clear()
    {
        if (_presenter is not null)
        {
            _presenter.SizeChanged -= OnSizeChanged;
            _presenter = null;
            _row = null;
        }
    }

    internal void Restore()
    {
        Clear();
        if (ReferenceEquals(_drawer.GetValue(_property), this))
        {
            _drawer.SetCurrentValue(_property, _template);
        }
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs args)
    {
        if (_row?.Height.IsAuto == true)
        {
            _layout.ScheduleHeight();
        }
    }
}
