namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Themes;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ToastPresentationPolicyFixture : IAsyncDisposable
{
    private readonly Window _window;

    public ToastPresentationPolicyFixture()
    {
        Session = new AppShellSession();
        Host = new AppShellOverlayHost { Session = Session };
        _window = new Window { Width = 480, Height = 400, Content = Host };
        _window.Styles.Add(new ShellTheme());
        _window.Show();
    }

    public AppShellOverlayHost Host { get; }
    public AppShellSession Session { get; }

    public Task<OverlayResult<bool>> ShowPolicyToast(ToastPresentationPolicyNotice notice) =>
        Session.Toasts.ShowAsync<ToastPresentationPolicyNotice, bool>(notice, static context => context.Input);

    public void CloseWindow() => _window.Close();

    public async ValueTask DisposeAsync()
    {
        if (_window.IsVisible)
        {
            _window.Close();
        }

        await Session.DisposeAsync();
    }

    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
}
