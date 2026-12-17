namespace AppShell.Avalonia.SampleApp.Composition;

using global::Avalonia.Controls;
using global::Avalonia;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Windows;
using global::AppShell.Avalonia.SampleApp.Views;

/// <summary>Own the comparison window and its DI scope until its asynchronous cleanup finishes.</summary>
internal sealed class SecondWindow : IAsyncDisposable
{
    private const string AlreadyOpen = "Close the comparison window before opening another one.";
    private const string PrimaryLabel = "Window 1";
    private const string SecondaryLabel = "Window 2";
    private const string SecondaryTitle = "AppShell · Window 2";
    private readonly SampleComposition _composition;
    private readonly MainWindow _parent;
    private readonly IDisposable _parameterBinding;
    private SampleWindowScope? _secondary;
    private Task _release = Task.CompletedTask;

    public SecondWindow(SampleComposition composition, MainWindow parent)
    {
        _composition = composition;
        _parent = parent;
        var panel = parent.EventsPanel;
        panel.WindowLabel.Text = PrimaryLabel;
        panel.OpenWindow.IsVisible = true;
        var windows = new ShellWindows<ShellSection>(CreateWindow, CreateSession);
        _parameterBinding = panel.OpenWindow.Bind(Button.CommandParameterProperty,
            parent.ShellControl.GetObservable(AppShell.SelectedSectionProperty));
        panel.OpenWindow.Command = windows.OpenCommand;
    }

    private AppShellSession CreateSession()
    {
        if (_secondary is not null || !_release.IsCompleted)
        {
            throw new InvalidOperationException(AlreadyOpen);
        }

        _secondary = _composition.CreateWindow();
        return _secondary.Window.Session;
    }

    private Window CreateWindow(ShellSection source, AppShellSession session)
    {
        var window = _secondary!.Window;
        window.Closed += OnClosed;
        try
        {
            window.ShellControl.SelectedItem = window.ShellControl.Items.OfType<ShellSection>()
                .First(section => section.Id == source.Id);
            window.Title = SecondaryTitle;
            window.EventsPanel.WindowLabel.Text = SecondaryLabel;
            window.ShowNavigationEvents();
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            _parent.EventsPanel.OpenWindow.IsEnabled = false;
            return window;
        }
        catch
        {
            window.Close();
            throw;
        }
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
        _parent.EventsPanel.OpenWindow.Command = null;
        _parameterBinding.Dispose();
        _secondary?.Window.Close();
        await _release;
    }
}
