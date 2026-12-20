namespace AppShell.Avalonia.Tests.Overlays.Dismissal.Support;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ModalDismissalFixture : IAsyncDisposable
{
    public AppShellSession Session { get; }
    public AppShell Shell { get; } = new();
    public AppShellOverlayHost Host { get; } = new();
    public Window Window { get; } = new() { Width = 760, Height = 520 };
    public TextBox Editor { get; } = new() { Text = "draft" };
    public List<ModalDismissTrigger> Triggers { get; } = [];
    public OverlayContext<int, string>? Context { get; private set; }
    public bool Allow { get; set; }

    public ModalDismissalFixture(AppShellSession? session = null)
    {
        Session = session ?? new AppShellSession();
        Shell.Session = Session;
        Shell.Items.Add(new ShellSection { Content = new ContentPage() });
        Host.Session = Session;
        Host.Content = Shell;
        Window.Content = Host;
        Window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        Window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        Host.Theme = Window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        Window.Show();
        Window.UpdateLayout();
    }

    public Task<OverlayResult<string>> Show(ModalPresentation mode) =>
        Session.Modals.ShowAsync<int, string>(1, CreateEditor, mode);

    public object CreateEditor(OverlayContext<int, string> context)
    {
        Context = context;
        context.Dismissal!.CanDismissAsync = request =>
        {
            Triggers.Add(request.Trigger);
            return ValueTask.FromResult(Allow);
        };
        return Editor;
    }

    public void Key(Key key, KeyModifiers modifiers = KeyModifiers.None) =>
        Editor.RaiseEvent(new KeyEventArgs
            { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers });

    public void Touch(Point point, bool swipe = false)
    {
        using var touch = Window.TouchBegin(point);
        if (swipe)
        {
            Window.TouchMove(touch, point + new Vector(0, 40));
            point += new Vector(0, 85);
            Window.TouchMove(touch, point);
        }

        Window.TouchEnd(touch, point);
    }

    public async Task LayoutAsync() =>
        await Dispatcher.UIThread.InvokeAsync(Window.UpdateLayout, DispatcherPriority.Background);

    public async Task ExpectClosedAsync(Task<OverlayResult<string>> shown)
    {
        await LayoutAsync();
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        await Session.DisposeAsync();
    }
}
