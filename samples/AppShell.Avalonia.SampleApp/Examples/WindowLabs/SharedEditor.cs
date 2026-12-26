namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Controls;
using static LabPane;

internal sealed class SharedEditor
{
    private readonly TextBox _original = new();
    private readonly TextBlock _hint = Label("");
    private readonly TextBlock _owner = Label("");
    private readonly TextBlock _result = Label("");
    private readonly Button _retry;
    private long _epoch;
    private long _queuedEpoch;
    private string _queuedText = "";
    private string _text = Pick("Согласовать срок поставки", "Agree on the delivery date");
    private TextBox? _second;
    private TextBox _writer;
    internal bool IsPreview => _second is not null && _writer == _original;

    internal SharedEditor(StackPanel body)
    {
        _writer = _original;
        _original.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty) TryWrite(_original, _epoch, _original.Text ?? "");
        };
        _retry = ActionButton(Pick("Выполнить запись A", "Run A’s write"), RunQueued);
        _retry.IsEnabled = false;
        body.Children.Add(Guide(Pick(
            "Измените текст в A, отложите запись и передайте права B. Исправьте текст в B, затем закройте B и выполните отложенную запись в A.",
            "Edit in A, queue a write, then transfer rights to B. Edit in B, close B and run the queued write in A.")));
        body.Children.Add(_owner);
        body.Children.Add(_original);
        body.Children.Add(ActionButton(Pick("Отложить запись A", "Queue a write from A"), Queue));
        body.Children.Add(_retry);
        body.Children.Add(_result);
        Refresh();
    }

    internal void Attach(StackPanel body)
    {
        var editor = new TextBox { Text = _text };
        _second = editor;
        editor.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty) TryWrite(editor, _epoch, editor.Text ?? "");
        };
        body.Children.Add(_hint);
        body.Children.Add(Guide(Pick(
            "Измените срок поставки. Копия в A обновится сразу, а запись из старой очереди A будет отклонена.",
            "Change the delivery date. A updates immediately, and a queued write from before the transfer will be rejected.")));
        body.Children.Add(editor);
        Refresh();
    }

    internal void Transfer()
    {
        if (_second is null || _writer != _original) return;
        _writer = _second;
        _epoch++;
        Refresh();
    }

    internal void Return()
    {
        _second = null;
        if (_writer == _original) return;
        _writer = _original;
        _epoch++;
        Refresh();
    }

    private void Refresh()
    {
        _original.Text = _text;
        _original.IsReadOnly = _writer != _original;
        if (_second is not null)
        {
            _second.IsReadOnly = IsPreview;
            if (IsPreview) _second.Text = _text;
            _hint.Text = IsPreview
                ? Pick("Только чтение. В A передайте права B.", "Read only. Transfer editing rights from A to B.")
                : Pick("Редактирует B. Закройте B, чтобы вернуть право записи в A.",
                    "B is editing. Close B to return editing rights to A.");
        }

        _owner.Text = Pick($"Редактирует {(_writer == _original ? "A" : "B")}  ·  Версия прав {_epoch}",
            $"Editing in {(_writer == _original ? "A" : "B")}  ·  Access version {_epoch}");
    }

    private bool TryWrite(TextBox caller, long epoch, string text)
    {
        if (caller != _writer || epoch != _epoch)
        {
            return false;
        }

        _text = text;
        Refresh();
        return true;
    }

    private void Queue()
    {
        _queuedEpoch = _epoch;
        _queuedText = _text;
        _retry.IsEnabled = true;
        _result.Text = Pick($"В очереди A · версия {_queuedEpoch}. Передайте права B и выполните запись.",
            $"Queued in A · version {_queuedEpoch}. Transfer rights to B and run the write.");
    }

    private void RunQueued()
    {
        _retry.IsEnabled = false;
        _result.Text = TryWrite(_original, _queuedEpoch, _queuedText)
            ? Pick("Запись A принята.", "A’s write was accepted.")
            : Pick("Запись A отклонена. Владелец или версия прав изменились.",
                "A’s write was rejected. The owner or access version has changed.");
    }
}
