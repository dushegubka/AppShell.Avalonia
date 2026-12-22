namespace AppShell.Avalonia.Overlays.Toasts;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.GestureRecognizers;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ToastSwipe : SwipeGestureRecognizer
{
    private const double DismissDistance = 48;

    private static readonly AttachedProperty<ToastSwipe?> _toastRecognizerProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, ContentPresenter, ToastSwipe?>("ToastRecognizer");

    private IPointer? _contact;
    private Point _start;
    private OverlayPresentation? _toast;
    private bool _recognized;

    internal static void UpdateToastSwipe(ContentPresenter presenter, AvaloniaPropertyChangedEventArgs args)
    {
        var direction = AppShellOverlayHost.GetToastSwipeDirection(presenter);
        var recognizer = presenter.GetValue(_toastRecognizerProperty);
        if (recognizer is null)
        {
            if (direction == ToastSwipeDirection.None)
            {
                return;
            }

            recognizer = new ToastSwipe { IsMouseEnabled = true };
            presenter.SetValue(_toastRecognizerProperty, recognizer);
            presenter.GestureRecognizers.Add(recognizer);
            presenter.AddHandler(InputElement.SwipeGestureEvent, recognizer.OnSwipe);
            presenter.DetachedFromVisualTree += recognizer.OnDetached;
        }

        recognizer.Cancel();
        recognizer.IsEnabled = direction != ToastSwipeDirection.None;
    }

    protected override void PointerPressed(PointerPressedEventArgs e)
    {
        if (!IsEnabled || _contact is not null || !e.Properties.IsLeftButtonPressed ||
            Target is not ContentPresenter { Content: OverlayPresentation toast } presenter)
        {
            return;
        }

        var overButton = false;
        for (var element = e.Source as Visual;
             element is not null && element != presenter;
             element = element.GetVisualParent())
        {
            // A drag over a release-mode button must cancel its click without dismissing the toast.
            if (element is Button and not ToggleSwitch)
            {
                overButton = true;
                break;
            }

            if (element is InputElement { Focusable: true } or TextBox or Thumb or
                ScrollViewer { ScrollBarMaximum.Y: > 0 } or ScrollViewer { ScrollBarMaximum.X: > 0 } or
                SelectableTextBlock or SelectingItemsControl)
            {
                return;
            }
        }

        var direction = AppShellOverlayHost.GetToastSwipeDirection(presenter);
        var vertical = direction is ToastSwipeDirection.Up or ToastSwipeDirection.Down;
        CanVerticallySwipe = overButton || vertical;
        CanHorizontallySwipe = overButton || !vertical;
        _contact = e.Pointer;
        _toast = overButton ? null : toast;
        _start = e.GetPosition(null);
        base.PointerPressed(e);
    }

    private void OnSwipe(object? sender, SwipeGestureEventArgs args)
    {
        if (ReferenceEquals(args.Source, Target))
        {
            _recognized = true;
            args.Handled = true;
        }
    }

    protected override void PointerReleased(PointerReleasedEventArgs e)
    {
        var toast = _toast;
        var recognized = _recognized && _contact == e.Pointer;
        base.PointerReleased(e);
        if (_contact != e.Pointer)
        {
            return;
        }

        var delta = e.GetPosition(null) - _start;
        Reset();
        if (!recognized || toast is null || Target is not ContentPresenter presenter ||
            !ReferenceEquals(presenter.Content, toast) ||
            presenter.FindAncestorOfType<AppShellOverlayHost>() is not { } host || !host.Toasts.Contains(toast))
        {
            return;
        }

        var direction = AppShellOverlayHost.GetToastSwipeDirection(presenter);
        if (direction == ToastSwipeDirection.Auto)
        {
            var center = presenter.TranslatePoint(new Point(presenter.Bounds.Width / 2, 0), host);
            direction = center?.X < host.Bounds.Width / 2 ? ToastSwipeDirection.Left : ToastSwipeDirection.Right;
        }

        var distance = direction switch
        {
            ToastSwipeDirection.Left => -delta.X,
            ToastSwipeDirection.Right => delta.X,
            ToastSwipeDirection.Up => -delta.Y,
            ToastSwipeDirection.Down => delta.Y,
            _ => 0
        };

        if (distance >= DismissDistance && distance > Math.Abs(CanVerticallySwipe ? delta.X : delta.Y))
        {
            toast.RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.Swipe);
        }
    }

    protected override void PointerCaptureLost(IPointer pointer)
    {
        if (_contact == pointer)
        {
            Reset();
        }

        base.PointerCaptureLost(pointer);
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs args) => Cancel();

    private void Cancel()
    {
        if (_contact is { } pointer)
        {
            PointerCaptureLost(pointer);
        }
    }

    private void Reset()
    {
        _contact = null;
        _toast = null;
        _recognized = false;
    }
}
