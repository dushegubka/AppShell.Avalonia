namespace AppShell.Avalonia.SampleApp.Examples.Expert.DetachDocument;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class DetachedEditorWindow : Window
{
    private readonly AppShellSession _session;
    private readonly DraftEditor _view;
    private readonly DraftCopy _initial;
    private bool _confirmed;
    private bool _asking;

    public DetachedEditorWindow(AppShellSession session, DraftCopy copy)
    {
        _session = session;
        _initial = Result = copy;
        _view = new DraftEditor(session, true);
        copy.ApplyTo(_view.Input);
        _view.Input.TextChanged += (_, _) => Describe();
        _view.AddAction(Pick("Вернуть с правками", "Return with edits"), Return, true);
        _view.AddAction(Pick("Закрыть окно", "Close window"), Close);
        Describe();

        Title = Pick("Заказ № 42 · Отдельный редактор", "Order 42 · Detached editor");
        RequestedThemeVariant = ThemeVariant.Light;
        Width = 480;
        Height = 470;
        MinWidth = 310;
        MinHeight = 340;
        Content = _view.Host;
        Closing += CheckClose;
    }

    internal DraftCopy Result { get; private set; }

    private void Describe()
    {
        _view.Status.Text = _initial.Text == _view.Input.Text
            ? Pick("Права записи в B. Текст совпадает с A.", "B owns the draft. The text matches A.")
            : Pick("В B есть правки. В A пока видна исходная версия.", "B has edits. A still shows its original copy.");
    }

    private void Return()
    {
        _confirmed = true;
        Close();
    }

    private async void CheckClose(object? sender, WindowClosingEventArgs args)
    {
        if (args.Cancel) return;
        if (_confirmed || !_asking && _view.Input.Text == _initial.Text)
        {
            Result = new DraftCopy(_view.Input);
            return;
        }

        args.Cancel = true;
        if (_asking) return;
        _asking = true;
        try
        {
            var confirmed = await _session.Dialogs.ConfirmAsync(Pick("Вернуть изменённый черновик в A?",
                "Return the edited draft to A?"));
            if (confirmed)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (IsVisible) Return();
                });
            }
            else
            {
                _view.Status.Text = Pick("Возврат отменён. Все правки остались в B.",
                    "Return cancelled. All edits are still in B.");
            }
        }
        finally
        {
            _asking = false;
        }
    }

    internal void CloseForShutdown() => Return();
}
