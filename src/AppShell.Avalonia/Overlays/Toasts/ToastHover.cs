namespace AppShell.Avalonia.Overlays.Toasts;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class ToastHover
{
    // Only inspect template controls when opting in or changing the template. The source may bind later.
    internal static void Update(AppShellOverlayHost host)
    {
        foreach (var child in host.GetTemplateDescendants())
        {
            if (child is not ItemsControl items)
            {
                continue;
            }

            items.ContainerPrepared -= OnPrepared;
            items.ContainerClearing -= OnClearing;
            if (host.PauseToastsOnHover)
            {
                items.ContainerPrepared += OnPrepared;
                items.ContainerClearing += OnClearing;
            }

            if (IsToastSource(items, host))
            {
                foreach (var container in items.GetRealizedContainers())
                {
                    Track(container, host.PauseToastsOnHover);
                }
            }
        }
    }

    private static bool IsToastSource(ItemsControl items, AppShellOverlayHost host) =>
        ReferenceEquals(items.ItemsSource, host.Toasts) ||
        ReferenceEquals(items.ItemsSource, host.CornerToasts) ||
        ReferenceEquals(items.ItemsSource, host.PositionedToasts);

    private static void OnPrepared(object? sender, ContainerPreparedEventArgs args)
    {
        if (sender is ItemsControl { TemplatedParent: AppShellOverlayHost host } items && IsToastSource(items, host))
        {
            Track(args.Container, true);
        }
    }

    private static void OnClearing(object? sender, ContainerClearingEventArgs args) => Track(args.Container, false);

    private static void Track(Control container, bool enabled)
    {
        if (container is not ContentPresenter presenter)
        {
            return;
        }

        presenter.PropertyChanged -= OnPresenterChanged;
        presenter.DetachedFromVisualTree -= OnDetached;
        if (enabled)
        {
            presenter.PropertyChanged += OnPresenterChanged;
            presenter.DetachedFromVisualTree += OnDetached;
        }

        SetHovered(presenter.Content, enabled && presenter.IsPointerOver);
    }

    private static void OnPresenterChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not ContentPresenter presenter)
        {
            return;
        }

        if (args.Property == ContentPresenter.ContentProperty)
        {
            SetHovered(args.OldValue, false);
        }
        else if (args.Property != InputElement.IsPointerOverProperty)
        {
            return;
        }

        SetHovered(presenter.Content, presenter.IsPointerOver);
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is ContentPresenter presenter)
        {
            SetHovered(presenter.Content, false);
        }
    }

    private static void SetHovered(object? content, bool hovered)
    {
        if (content is OverlayPresentation { IsToast: true } presentation)
        {
            presentation.Toast.Lifetime?.SetHovered(hovered);
        }
    }
}
