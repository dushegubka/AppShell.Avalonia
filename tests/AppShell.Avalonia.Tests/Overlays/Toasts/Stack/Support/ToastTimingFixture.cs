namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Themes;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class ToastTimingFixture : IAsyncDisposable
{
    public ToastTimingFixture(int limit, TimeSpan? defaultToastDuration = null)
    {
        Session = defaultToastDuration is { } duration
            ? new AppShellSession(Clock) { DefaultToastDuration = duration }
            : new AppShellSession(Clock);
        Host = new AppShellOverlayHost { Session = Session, MaxVisibleToasts = limit };
        Window = new Window { Width = 480, Height = 400, Content = Host };
        Window.Styles.Add(new ShellTheme());
        Window.Show();
    }

    public ManualClock Clock { get; } = new();
    public AppShellSession Session { get; }
    public AppShellOverlayHost Host { get; }
    public Window Window { get; }

    public async ValueTask DisposeAsync()
    {
        if (Window.IsVisible)
        {
            Window.Close();
        }

        await Session.DisposeAsync();
    }
}
