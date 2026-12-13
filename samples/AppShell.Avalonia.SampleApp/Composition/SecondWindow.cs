namespace AppShell.Avalonia.SampleApp.Composition;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.SampleApp.Views;

/// <summary>Own the comparison window and its DI scope until its asynchronous cleanup finishes.</summary>
internal sealed class SecondWindow : IAsyncDisposable
{
    private const string PrimaryLabel = "Window 1";
    private const string SecondaryLabel = "Window 2";
    private const string SecondaryTitle = "AppShell · Window 2";
    private readonly SampleComposition _composition;
    private readonly MainWindow _parent;
    private SampleWindowScope? _secondary;
    private Task _release = Task.CompletedTask;

    public SecondWindow(SampleComposition composition, MainWindow parent)
    {
        _composition = composition;
        _parent = parent;
        var panel = parent.EventsPanel;
        panel.WindowLabel.Text = PrimaryLabel;
        panel.OpenWindow.IsVisible = true;
        panel.OpenWindow.Click += OnOpen;
    }

    private void OnOpen(object? sender, RoutedEventArgs args)
    {
        if (_secondary is not null || !_release.IsCompleted)
        {
            return;
        }

        _secondary = _composition.CreateWindow();
        _parent.EventsPanel.OpenWindow.IsEnabled = false;
        var window = _secondary.Window;
        window.Title = SecondaryTitle;
        window.EventsPanel.WindowLabel.Text = SecondaryLabel;
        window.ShowNavigationEvents();
        window.Closed += OnClosed;
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        window.Show(_parent);
    }

    private void OnClosed(object? sender, EventArgs args)
    {
        if (_secondary is { } scope)
        {
            scope.Window.Closed -= OnClosed;
            _secondary = null;
            _release = ReleaseAsync(scope);
        }
    }

    private async Task ReleaseAsync(SampleWindowScope scope)
    {
        try
        {
            await scope.DisposeAsync();
        }
        finally
        {
            _parent.EventsPanel.OpenWindow.IsEnabled = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _parent.EventsPanel.OpenWindow.Click -= OnOpen;
        _secondary?.Window.Close();
        await _release;
    }
}
