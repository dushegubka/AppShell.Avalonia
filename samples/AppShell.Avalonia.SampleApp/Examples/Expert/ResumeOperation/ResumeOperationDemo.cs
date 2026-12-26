namespace AppShell.Avalonia.SampleApp.Examples.Expert.ResumeOperation;

using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using static global::AppShell.Avalonia.SampleApp.Examples.ModalLabs.ModalUi;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class ResumeOperationDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();

    private readonly TextBox _title = new()
    {
        Text = Pick("Согласовать чертежи", "Approve drawings"),
        MaxLength = 72,
        MinHeight = 42,
        TextWrapping = TextWrapping.Wrap
    };

    private readonly TextBlock _status = Label(string.Empty);
    private readonly TextBlock _count = Label(string.Empty);
    private readonly TextBlock _outcome = Label(string.Empty);
    private readonly Button _send = MakeButton(Pick("Отправить заявку", "Send request"), true);
    private readonly Button _newDraft;
    private readonly Button _expire;
    private readonly List<string> _outbox = [];
    private bool _signedIn;
    private bool _sent;

    internal ResumeOperationDemo()
    {
        _newDraft = ActionButton(Pick("Новая заявка", "New request"), NewDraft);
        _expire = ActionButton(Pick("Завершить сеанс", "Expire session"), () =>
        {
            _signedIn = false;
            Refresh();
        });
        _send.MinHeight = _newDraft.MinHeight = _expire.MinHeight = 42;
        _send.Click += async (_, _) => await SendAsync();
        _title.TextChanged += (_, _) => Refresh();
        _count.FontWeight = FontWeight.SemiBold;
        var editor = Panel(Pick("Заявка на согласование", "Approval request"),
            _status, Label(Pick("Тема заявки", "Request subject")), _title, _send, _newDraft,
            _count, _outcome, _expire);
        var host = new AppShellOverlayHost
        {
            Session = _session,
            Content = editor,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };
        host.Resources["AppShell.Overlay.DismissLabel"] = Pick("Закрыть", "Dismiss");
        host.Resources["AppShell.Overlay.DialogLabel"] = Pick("Диалог", "Dialog");
        Content = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Light,
            Child = new Border
            {
                Background = Brush.Parse("#F2F4FF"),
                Child = host
            }
        };
        Refresh();
    }

    private async Task SendAsync()
    {
        if (!_send.IsEnabled)
        {
            return;
        }

        var draft = _title.Text!.Trim();
        _title.IsReadOnly = true;
        Refresh();
        if (!_signedIn)
        {
            var result = await _session.Dialogs.ShowAsync<string, bool>(draft, SignIn);
            if (result is not OverlayResult<bool>.Completed { Value: true })
            {
                _title.IsReadOnly = false;
                _outcome.Text = Pick("Отправка отменена. Черновик сохранён.",
                    "Sending canceled. Your draft is intact.");
                Refresh();
                return;
            }

            _signedIn = true;
        }

        _outbox.Add(draft);
        _sent = true;
        _outcome.Text = Pick("Отправлено: ", "Sent: ") + draft;
        Refresh();
    }

    private static Control SignIn(OverlayContext<string, bool> context)
    {
        var subject = Label(context.Input);
        subject.FontWeight = FontWeight.SemiBold;
        return Panel(Pick("Войти снова", "Sign in again"),
            Label(Pick("Сеанс истёк. Подтвердите отправку из учебной учётной записи Анны.",
                "Your session expired. Sign in with Anna’s demo account to send this request.")),
            subject,
            ActionButton(Pick("Войти и отправить", "Sign in and send"), () => context.Complete(true), true),
            ActionButton(Pick("Отмена", "Cancel"), context.Cancel));
    }

    private void NewDraft()
    {
        _title.IsReadOnly = false;
        _sent = false;
        _title.Clear();
        _outcome.Text = string.Empty;
        Refresh();
        _title.Focus();
    }

    private void Refresh()
    {
        _status.Text = _signedIn
            ? Pick("Анна · Сеанс активен", "Anna · Signed in")
            : Pick("Сеанс истёк. При отправке понадобится повторный вход.",
                "Session expired. Sending requires a new sign-in.");
        _count.Text = Pick("Заявок отправлено: ", "Requests sent: ") + _outbox.Count;
        _outcome.IsVisible = !string.IsNullOrEmpty(_outcome.Text);
        _send.IsEnabled = !_title.IsReadOnly && !string.IsNullOrWhiteSpace(_title.Text);
        _newDraft.IsVisible = _sent;
        _expire.IsVisible = _signedIn;
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
