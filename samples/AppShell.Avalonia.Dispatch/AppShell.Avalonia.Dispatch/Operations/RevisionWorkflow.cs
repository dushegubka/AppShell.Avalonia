namespace AppShell.Avalonia.Dispatch.Operations;

using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class RevisionWorkflow
{
    private const string PendingMessage = "Изменение этого рейса уже ждёт согласования";
    private const string Sent = "{0} · заявка отправлена";
    private const string Changed = "{0} · график обновлён";
    private const string Rejected = "{0} · заявка отклонена";
    private const string Expired = "Смена изменилась. Откройте рейс заново.";
    private const string Invalid = "Проверьте параметры рейса";
    private const string ResetPrompt = "Начать смену заново во всех окнах? Заявки и изменения будут сброшены.";
    private const string ResetDone = "Начальные данные смены восстановлены";
    private const string TicketPrompt = "Отклонить заявку {0} для поезда {1}?";
    private readonly DispatchShift _shift;
    private readonly AppShellSession _session;

    public RevisionWorkflow(DispatchShift shift, AppShellSession session)
    {
        _shift = shift;
        _session = session;
    }

    public async Task EditAsync(TrainRun run, CancellationToken token)
    {
        if (_shift.Pending(run.Number))
        {
            _session.Toasts.Notify(PendingMessage);
            return;
        }

        var edit = await _session.Modals.ShowAsync(AppShellOverlays.Revision, run, token);
        if (edit is OverlayResult<Revision>.Completed completed)
        {
            Notify(_shift.Submit(completed.Value), run);
        }
    }

    public async Task ResolveAsync(Ticket request, bool approve, CancellationToken token)
    {
        if (!approve && !await ConfirmAsync(string.Format(TicketPrompt, request.Code, request.Draft.Run.Code), token))
        {
            return;
        }

        Notify(_shift.Resolve(request, approve), request.Draft.Run);
    }

    public async Task<bool> ResetAsync(CancellationToken token)
    {
        if (!await ConfirmAsync(ResetPrompt, token))
        {
            return false;
        }

        _shift.Reset();
        _session.Toasts.Notify(ResetDone);
        return true;
    }

    private async Task<bool> ConfirmAsync(string message, CancellationToken token) =>
        await _session.Dialogs.ShowAsync(AppShellOverlays.Confirm, message, token) is
            OverlayResult<bool>.Completed { Value: true };

    private void Notify(Decision result, TrainRun run)
    {
        var message = result switch
        {
            Decision.Submitted => string.Format(Sent, run.Code),
            Decision.Approved => string.Format(Changed, run.Code),
            Decision.Rejected => string.Format(Rejected, run.Code),
            Decision.Pending => PendingMessage,
            Decision.Invalid => Invalid,
            _ => Expired
        };
        _session.Toasts.Notify(message);
    }
}
