namespace AppShell.Avalonia.Overlays.Toasts;

using global::Avalonia;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.Input.GestureRecognizers;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal static class ToastSwipe
{
    private static readonly AttachedProperty<SwipeGestureRecognizer?> _toastRecognizerProperty =
        AvaloniaProperty.RegisterAttached<AppShellOverlayHost, ContentPresenter, SwipeGestureRecognizer?>(
            "ToastRecognizer");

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

            recognizer = new SwipeGestureRecognizer { IsMouseEnabled = true };
            presenter.SetValue(_toastRecognizerProperty, recognizer);
            presenter.GestureRecognizers.Add(recognizer);
            presenter.AddHandler(InputElement.SwipeGestureEvent, OnToastSwipe);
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

        var direction = AppShellOverlayHost.GetToastSwipeDirection(presenter);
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
