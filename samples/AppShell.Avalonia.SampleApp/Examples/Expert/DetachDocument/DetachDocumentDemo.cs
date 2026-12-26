namespace AppShell.Avalonia.SampleApp.Examples.Expert.DetachDocument;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Windows;
using Microsoft.Extensions.DependencyInjection;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class DetachDocumentDemo : UserControl, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly ServiceProvider _services;
    private readonly TextBox _editor;
    private readonly Button _detach;
    private readonly TextBlock _status;
    private DetachedEditorWindow? _other;
    private Task _transfer = Task.CompletedTask;
    private bool _leaving;

    internal DetachDocumentDemo()
    {
        var view = new DraftEditor(_session, false);
        _editor = view.Input;
        _editor.Text = Pick("Доставить 24 стула к пятнице.\nПодтвердить время разгрузки.",
            "Deliver 24 chairs by Friday.\nConfirm the unloading time.");
        _status = view.Status;
        _status.Text = Pick("Права записи в A. Черновик хранится в памяти.",
            "A owns the draft. Changes stay in memory.");
        _detach = view.AddAction(DetachLabel, Open, true);
        Content = view.Host;
        _services = new ServiceCollection()
            .AddScoped(_ => new DraftCopy(_editor))
            .AddAppShell(shell => shell.ForWindow<DetachedEditorWindow>(_ => { }))
            .BuildServiceProvider(validateScopes: true);
    }

    private static string DetachLabel => Pick("В отдельное окно", "Detach document");

    private void Open()
    {
        if (_other is { } existing)
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Activate();
            return;
        }

        if (!_leaving && _transfer.IsCompleted) _transfer = OpenEditorAsync();
    }

    private async Task OpenEditorAsync()
    {
        _editor.IsReadOnly = true;
        _detach.IsEnabled = false;
        try
        {
            var editor = await _services.OpenShellWindowAsync<DetachedEditorWindow>();
            _other = editor;
            _status.Text = Pick("Редактирует B. Здесь осталась копия для чтения. Закройте B, чтобы вернуть черновик.",
                "B is editing. This copy is read only until the draft comes back.");
            _detach.Content = Pick("Перейти в B", "Switch to B");
            _detach.IsEnabled = true;
            if (_leaving) editor.CloseForShutdown();
            await editor.WhenShellWindowClosedAsync();
            editor.Result.ApplyTo(_editor);
            _status.Text = Pick("Черновик вернулся в A. Сессия B и её область DI освобождены.",
                "Draft returned to A. B’s session and DI scope have been released.");
        }
        catch (Exception exception)
        {
            _other?.Result.ApplyTo(_editor);
            _status.Text = Pick($"Черновик остался в A. Не удалось завершить перенос: {exception.Message}",
                $"A kept the draft. Transfer could not finish: {exception.Message}");
        }
        finally
        {
            _other = null;
            _editor.IsReadOnly = false;
            _detach.Content = DetachLabel;
            _detach.IsEnabled = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_leaving) return;
        _leaving = true;
        _other?.CloseForShutdown();
        await _transfer;
        await _services.DisposeAsync();
        await _session.DisposeAsync();
    }
}
