namespace AppShell.Avalonia.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.Input.GestureRecognizers;
using global::Avalonia.VisualTree;

public sealed partial class AppShellOverlayHost
{
    public static readonly AttachedProperty<ToastSwipeDirection> ToastSwipeDirectionProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, Control, ToastSwipeDirection>(
            nameof(ToastSwipeDirection));

    private static readonly AttachedProperty<SwipeGestureRecognizer?> _toastRecognizerProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, ContentPresenter, SwipeGestureRecognizer?>(
            "ToastRecognizer");

    public ToastSwipeDirection ToastSwipeDirection
    {
        get => GetValue(ToastSwipeDirectionProperty);
        set => SetValue(ToastSwipeDirectionProperty, value);
    }

    public static ToastSwipeDirection GetToastSwipeDirection(Control control) =>
        control.GetValue(ToastSwipeDirectionProperty);

    public static void SetToastSwipeDirection(Control control, ToastSwipeDirection direction) =>
        control.SetValue(ToastSwipeDirectionProperty, direction);

    private static void UpdateToastSwipe(ContentPresenter presenter, AvaloniaPropertyChangedEventArgs args)
    {
        var direction = GetToastSwipeDirection(presenter);
        var recognizer = presenter.GetValue(_toastRecognizerProperty);
        if (recognizer is null)
        {
            if (direction == ToastSwipeDirection.None)
            {
                return;
            }

            recognizer = new SwipeGestureRecognizer { IsMouseEnabled = true };
            presenter.SetValue(_toastRecognizerProperty, recognizer);
            presenter.GestureRecognizers.Add(recognizer);
            presenter.AddHandler(SwipeGestureEvent, OnToastSwipe);
        }

        recognizer.IsEnabled = direction != ToastSwipeDirection.None;
        recognizer.CanVerticallySwipe = direction is ToastSwipeDirection.Up or ToastSwipeDirection.Down;
        recognizer.CanHorizontallySwipe = !recognizer.CanVerticallySwipe;
    }

    private static void OnToastSwipe(object? sender, SwipeGestureEventArgs args)
    {
        if (sender is not ContentPresenter { Content: OverlayPresentation toast } presenter ||
            !ReferenceEquals(presenter, args.Source) ||
            presenter.FindAncestorOfType<AppShellOverlayHost>() is not { } host || !host.Toasts.Contains(toast))
        {
            return;
        }

        var direction = GetToastSwipeDirection(presenter);
        if (direction == ToastSwipeDirection.Auto)
        {
            var center = presenter.TranslatePoint(new Point(presenter.Bounds.Width / 2, 0), host);
            direction = center?.X < host.Bounds.Width / 2 ? ToastSwipeDirection.Left : ToastSwipeDirection.Right;
        }

        var matches = direction switch
        {
            ToastSwipeDirection.Left => args.SwipeDirection == SwipeDirection.Left,
            ToastSwipeDirection.Right => args.SwipeDirection == SwipeDirection.Right,
            ToastSwipeDirection.Up => args.SwipeDirection == SwipeDirection.Up,
            ToastSwipeDirection.Down => args.SwipeDirection == SwipeDirection.Down,
            _ => false
        };

        if (matches)
        {
            args.Handled = true;
            toast.RequestDismiss(OverlayDismissal.Dismissed, ModalDismissTrigger.Swipe);
        }
    }
}
