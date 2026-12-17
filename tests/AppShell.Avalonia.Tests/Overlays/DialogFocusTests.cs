namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class DialogFocusTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CustomDialogPresenter_FocusesQueuedEditorsThenRestoresOpener(bool presentContentDirectly)
    {
        await using var session = new AppShellSession();
        var opener = new Button { Content = "Open" };
        var host = new AppShellOverlayHost
        {
            Session = session,
            Template = new FuncControlTemplate<AppShellOverlayHost>((control, _) =>
            {
                var presenter = new ContentPresenter
                {
                    Name = presentContentDirectly ? "DialogPresenter" : "MyDialog"
                };
                if (presentContentDirectly)
                {
                    control.PropertyChanged += (_, change) =>
                    {
                        if (change.Property == AppShellOverlayHost.DialogProperty)
                        {
                            presenter.Content = control.Dialog?.Content;
                        }
                    };
                }
                else
                {
                    presenter.ContentTemplate = new FuncDataTemplate<OverlayPresentation>(
                        (presentation, _) => presentation?.Content as Control);
                    presenter.Bind(ContentPresenter.ContentProperty, control.GetObservable(AppShellOverlayHost.DialogProperty));
                }

                return new StackPanel { Children = { opener, presenter } };
            })
        };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            Assert.True(opener.Focus());
            var firstEditor = new TextBox { Text = "First" };
            var secondEditor = new TextBox { Text = "Second" };
            var first = session.Dialogs.ShowAsync<int, string>(1, _ => firstEditor);
            var second = session.Dialogs.ShowAsync<int, string>(2, _ => secondEditor);
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Assert.Same(firstEditor, host.Dialog?.Content);
            Assert.Same(firstEditor, window.FocusManager?.GetFocusedElement());

            host.Dialog!.DismissCommand.Execute(null);
            await first.WaitAsync(TimeSpan.FromSeconds(5));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Assert.Same(secondEditor, host.Dialog?.Content);
            Assert.Same(secondEditor, window.FocusManager?.GetFocusedElement());

            host.Dialog!.DismissCommand.Execute(null);
            await second.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Same(opener, window.FocusManager?.GetFocusedElement());
        }
        finally
        {
            window.Close();
        }
    }
}
