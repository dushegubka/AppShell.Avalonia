namespace AppShell.Avalonia;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

/// <summary>Hosts top-level pages and adapts tab placement to the width of the shell.</summary>
public sealed class AppShell : TabbedPage
{
    public static readonly StyledProperty<AppShellSession?> SessionProperty =
        AvaloniaProperty.Register<AppShell, AppShellSession?>(nameof(Session));

    public static readonly StyledProperty<bool> IsAdaptiveProperty =
        AvaloniaProperty.Register<AppShell, bool>(nameof(IsAdaptive), true);

    public static readonly StyledProperty<double> WideLayoutMinWidthProperty =
        AvaloniaProperty.Register<AppShell, double>(nameof(WideLayoutMinWidth), 800,
            validate: width => double.IsFinite(width) && width > 0);

    static AppShell()
    {
        TabPlacementProperty.OverrideMetadata<AppShell>(new StyledPropertyMetadata<TabPlacement>(
            coerce: static (control, placement) => ((AppShell)control).ResolvePlacement(placement)));
    }

    public bool IsAdaptive
    {
        get => GetValue(IsAdaptiveProperty);
        set => SetValue(IsAdaptiveProperty, value);
    }

    private readonly AppShellSession _defaultSession = new();
    private AppShellSession? _attachedSession;

    public AppShellSession? Session
    {
        get => GetValue(SessionProperty);
        set => SetValue(SessionProperty, value);
    }

    public IAppShellNavigation ShellNavigation => (Session ?? _defaultSession).Navigation;

    public double WideLayoutMinWidth
    {
        get => GetValue(WideLayoutMinWidthProperty);
        set => SetValue(WideLayoutMinWidthProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(TabbedPage);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AttachSession();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        var previous = _attachedSession;
        _attachedSession = null;
        previous?.Detach(this);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SessionProperty && _attachedSession is not null)
        {
            AttachSession();
        }
        else if (change.Property == SelectedPageProperty)
        {
            _attachedSession?.UpdateSelection();
        }

        if (change.Property == BoundsProperty || change.Property == IsAdaptiveProperty ||
            change.Property == WideLayoutMinWidthProperty)
        {
            CoerceValue(TabPlacementProperty);
        }
    }

    private void AttachSession()
    {
        var session = Session ?? _defaultSession;
        session.Attach(this);
        var previous = _attachedSession;
        _attachedSession = session;
        if (previous is not null && !ReferenceEquals(previous, session))
        {
            previous.Detach(this);
        }

        if (ReferenceEquals(_attachedSession, session))
        {
            session.UpdateSelection();
        }
    }

    private TabPlacement ResolvePlacement(TabPlacement placement)
    {
        if (!IsAdaptive)
        {
            return placement;
        }

        return Bounds.Width >= WideLayoutMinWidth ? TabPlacement.Left : TabPlacement.Bottom;
    }
}
