namespace AppShell.Avalonia.Tests.Overlays.Nesting.Support;

using global::Avalonia.Controls;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

internal sealed class NestedModalFixture : IAsyncDisposable
{
    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;
    private readonly Window _window;

    public NestedModalFixture(ModalPresentation? presentation = null)
    {
        _services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShell(options => options.DefaultModalPresentation = presentation ?? ModalPresentation.Dialog)
            .BuildServiceProvider(validateScopes: true);
        _scope = _services.CreateAsyncScope();
        Session = _scope.ServiceProvider.GetRequiredService<AppShellSession>();
        Probe = _services.GetRequiredService<OverlayProbe>();

        Host = new AppShellOverlayHost { Session = Session, Content = new Button { Content = "Open" } };
        _window = new Window { Width = 760, Height = 520, Content = Host };
        _window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        _window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        Host.Theme = _window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        _window.Show();
        _window.UpdateLayout();
    }

    public AppShellOverlayHost Host { get; }
    public AppShellSession Session { get; }
    public OverlayProbe Probe { get; }

    public async Task<Parent> OpenParentAsync(ModalPresentation presentation)
    {
        var editor = new TextBox();
        var opened = new TaskCompletionSource<OverlayContext<int, string>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = Session.Modals.ShowAsync<int, string>(1, context =>
        {
            opened.SetResult(context);
            return editor;
        }, presentation);
        return new Parent(await opened.Task.WaitAsync(Timeout), editor, pending);
    }

    public Task<NumberPickerViewModel> ReadPickerAsync() => Probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(Timeout);

    public async Task LayoutAsync() =>
        await Dispatcher.UIThread.InvokeAsync(_window.UpdateLayout, DispatcherPriority.Background);

    public async ValueTask DisposeAsync()
    {
        _window.Close();
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
    }
}
