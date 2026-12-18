namespace AppShell.Avalonia.SampleApp.Views;

using System.Globalization;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.Examples;

internal sealed partial class NotificationsPage : ContentPage
{
    private const string ToastPolicyWaiting =
        "The ordinary toast uses the {0:g}-second session timeout. Finish the check to show the review toast.";

    private const string ToastPolicyFinished =
        "Ordinary toast: {0:g} seconds (session). Review toast: {1:g} seconds (policy). The muted notice was discarded.";

    private const string ToastPolicyInterrupted = "The background check ended before a decision was applied.";
    private readonly AppShellSession _session;
    private readonly AppShellOverlayHost _layers;
    private ToastPolicyDemo? _toastPolicyDemo;

    internal NotificationsPage(AppShellSession session, AppShellOverlayHost layers)
    {
        _session = session;
        _layers = layers;
        InitializeComponent();
    }

    private async void RunToastPolicyDemo(object? sender, RoutedEventArgs args)
    {
        var demo = new ToastPolicyDemo(_session.Toasts);
        var previousPolicy = _layers.ToastStackPolicy;
        _toastPolicyDemo = demo;
        StartToastPolicyDemo.IsEnabled = false;
        ReleaseToastPolicyDemo.IsEnabled = true;
        var sessionSeconds = _session.DefaultToastDuration.TotalSeconds;
        ToastPolicyStatus.Text = string.Format(CultureInfo.CurrentCulture, ToastPolicyWaiting, sessionSeconds);
        _layers.ToastStackPolicy = demo.Policy;

        try
        {
            var (muted, important) = demo.Run();
            var result = await muted;
            ToastPolicyStatus.Text = result == OverlayDismissal.DismissedByPolicy
                ? string.Format(CultureInfo.CurrentCulture, ToastPolicyFinished, sessionSeconds,
                    ToastPolicyDemo.ReviewDuration.TotalSeconds)
                : ToastPolicyInterrupted;
            await important;
        }
        finally
        {
            if (ReferenceEquals(_layers.ToastStackPolicy, demo.Policy))
            {
                _layers.ToastStackPolicy = previousPolicy;
            }

            _toastPolicyDemo = null;
            StartToastPolicyDemo.IsEnabled = true;
            ReleaseToastPolicyDemo.IsEnabled = false;
        }
    }

    private void FinishToastPolicyDemo(object? sender, RoutedEventArgs args)
    {
        ReleaseToastPolicyDemo.IsEnabled = false;
        _toastPolicyDemo?.Finish();
    }
}
