namespace AppShell.Avalonia.Overlays.BottomSheets;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;

/// <summary>Measures one drawer slot independently of the height currently being animated.</summary>
internal sealed class BottomSheetMeasure : ContentPresenter
{
    private static readonly IDataTemplate
        _emptyTemplate = new FuncDataTemplate(static _ => true, static (_, _) => null);

    private readonly SheetDrawer _owner;
    private readonly StyledProperty<IDataTemplate?> _property;
    private readonly IDataTemplate _adapter;
    private readonly IDataTemplate? _template;

    private BottomSheetMeasure(SheetDrawer owner, StyledProperty<IDataTemplate?> property, IDataTemplate? template)
    {
        _owner = owner;
        _property = property;
        _template = template;
        _adapter = new FuncDataTemplate<object?>((data, _) =>
        {
            if (data is null)
            {
                return null;
            }

            Content = data;
            ContentTemplate = _template;
            return this;
        });
    }

    internal void ClearContent()
    {
        ContentTemplate = _emptyTemplate;
        Content = null;
        UpdateChild();
    }

    internal double MeasuredHeight { get; private set; }

    internal static void Update(ref BottomSheetMeasure? part, SheetDrawer owner,
        StyledProperty<IDataTemplate?> property, bool enabled)
    {
        if (owner.BottomSheetDrawer is not { } drawer)
        {
            return;
        }

        var template = drawer.GetValue(property);
        if (part is not null)
        {
            var installed = ReferenceEquals(template, part._adapter);
            if (installed && enabled)
            {
                part.InvalidateMeasure();
                return;
            }

            var original = part._template;
            part.ClearContent();
            part = null;
            if (installed)
            {
                drawer.SetCurrentValue(property, original);
            }
        }

        if (enabled)
        {
            part = new BottomSheetMeasure(owner, property, template);
            drawer.SetCurrentValue(property, part._adapter);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var limit = _owner.HeightLimit;
        if (_property == DrawerPage.DrawerTemplateProperty)
        {
            limit = Math.Max(0, limit - _owner.HeaderAndFooterHeight);
        }

        var desired = base.MeasureOverride(availableSize.WithHeight(limit));
        if (!MeasuredHeight.Equals(desired.Height) && _property != DrawerPage.DrawerTemplateProperty)
        {
            _owner.InvalidateBody();
        }

        MeasuredHeight = desired.Height;
        _owner.ScheduleHeight();
        return desired;
    }
}
