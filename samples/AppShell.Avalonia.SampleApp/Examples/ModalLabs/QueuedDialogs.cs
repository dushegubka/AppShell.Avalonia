namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using static ModalUi;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class QueuedDialogs
{
    internal static Control Invoice(AppShellSession session)
    {
        var summary = Label(Pick("Один вопрос может ждать за открытой накладной.",
            "One request can wait behind this waybill."));
        var manual = Run(Pick("Отправить копию вручную", "Send a copy manually"), async () =>
        {
            if (await session.Dialogs.ConfirmAsync(Pick("Отправить копию накладной?", "Send a copy of the waybill?")))
            {
                summary.Text = Pick("Копия отправлена", "Copy sent");
            }
        }, false);
        manual.IsVisible = false;
        return Panel(Pick("Накладная № 45", "Waybill #45"), summary, Run(Pick("Открыть накладную", "Open waybill"),
            async () =>
            {
                manual.IsVisible = false;
                Task<OverlayResult<bool>>? print = null;
                var state = Label(Pick("Запросите печать, затем отправку копии.",
                    "Request printing first, then request a copy."));
                await session.Dialogs.ShowAsync<string, bool>(Pick("Накладная № 45", "Waybill #45"), context =>
                {
                    var send = Run(Pick("Запросить отправку", "Request a copy"), async () =>
                    {
                        if (await session.Dialogs.ConfirmDetailedAsync(Pick("Отправить копию?", "Send a copy?")) is
                            OverlayResult<bool>.Closed(OverlayDismissal.QueueFull))
                        {
                            manual.IsVisible = true;
                            state.Text = Pick("QueueFull · Копию можно отправить вручную после печати.",
                                "QueueFull · Send a copy manually after printing.");
                        }
                    }, false);
                    send.IsEnabled = false;
                    var printButton = MakeButton(Pick("Запросить печать", "Request printing"), false);
                    printButton.Click += (_, _) =>
                    {
                        print = session.Dialogs.ConfirmDetailedAsync(Pick("Распечатать накладную?",
                            "Print the waybill?"));
                        state.Text = Pick("Печать в очереди · занято 1 из 1", "Print queued · 1 of 1 slots taken");
                        send.IsEnabled = true;
                        printButton.IsEnabled = false;
                    };
                    return Panel(context.Input, state, printButton, send,
                        ActionButton(Pick("Закрыть накладную", "Close waybill"), context.Cancel, true));
                });
                summary.Text = print is null
                    ? Pick("Печать не запрошена", "Printing not requested")
                    : await print is OverlayResult<bool>.Completed(true)
                        ? Pick("Отправлено на печать", "Sent to printer")
                        : Pick("Печать отменена", "Printing cancelled");
            }), manual);
    }

    internal static Control Document(AppShellSession session)
    {
        var status = Label(Pick("Подтверждение отправки встанет в очередь за просмотром.",
            "The send prompt will wait until the preview closes."));
        return Panel(Pick("Документ № 19", "Document #19"), status, Run(Pick("Открыть просмотр", "Open preview"),
            async () =>
            {
                using var removed = new CancellationTokenSource();
                var state = Label(Pick("Отправка ожидает подтверждения.", "Sending awaits confirmation."));
                var preview = session.Dialogs.ShowAsync<string, bool>(Pick("Просмотр документа", "Document preview"),
                    context =>
                        Panel(context.Input, state, ActionButton(Pick("Удалить документ", "Delete document"), () =>
                        {
                            removed.Cancel();
                            state.Text = Pick("Документ удалён · запрос снят с очереди",
                                "Document deleted · Request removed from queue");
                        }), ActionButton(Pick("Закрыть просмотр", "Close preview"), context.Cancel, true)));
                try
                {
                    var send = session.Dialogs.ConfirmDetailedAsync(
                        Pick("Отправить документ № 19?", "Send document #19?"), removed.Token);
                    await preview;
                    var response = await send;
                    status.Text = response switch
                    {
                        _ when removed.IsCancellationRequested => Pick("Документ удалён · запрос отменён",
                            "Document deleted · Request cancelled"),
                        OverlayResult<bool>.Completed(true) => Pick("Документ отправлен", "Document sent"),
                        _ => Pick("Отправка отменена", "Sending cancelled")
                    };
                }
                catch (OperationCanceledException) when (removed.IsCancellationRequested)
                {
                    status.Text = Pick("Документ удалён · запрос отменён", "Document deleted · Request cancelled");
                }
            }));
    }

    internal static Control Order(AppShellSession session)
    {
        var state = Label(Pick("Заказ № 312 ожидает согласования.", "Order #312 is awaiting approval."));
        return Panel(Pick("Заказы", "Orders"), state, Run(Pick("Открыть заказ", "Open order"), async () =>
        {
            const int id = 312;
            var page = ModalLabsFactory.Page(Panel(Pick($"Заказ № {id}", $"Order #{id}"),
                Label(Pick("Консультация · 3 500 ₽", "Consulting · ₽3,500")),
                Label(Pick("Открываем карточку и ставим согласование в очередь…",
                    "Opening the order and queuing approval…"))));
            var nav = session.Navigation;
            if (await nav.GetCurrentPageScopeAsync() is not { } root ||
                await nav.PushAsync(new ShellPageRequest(page)) != NavigationResult.Completed)
            {
                state.Text = Pick("Не удалось открыть карточку", "Could not open the order");
                return;
            }

            var owner = await nav.GetCurrentPageScopeAsync();
            if (owner is null)
            {
                await nav.PopToAsync(root);
                state.Text = Pick("Заказ закрыт до согласования", "Order closed before approval");
                return;
            }

            var preview = session.Dialogs.ShowAsync<int, bool>(id, context =>
                Panel(Pick($"Заказ № {context.Input}", $"Order #{context.Input}"),
                    Label(Pick("Согласование ожидает в очереди за этой формой.",
                        "The approval prompt is waiting behind this form.")),
                    Run(Pick("Удалить карточку", "Remove order page"), async () =>
                    {
                        if (await nav.PopToAsync(root) == NavigationResult.Completed)
                        {
                            context.Cancel();
                        }
                    }, false),
                    ActionButton(Pick("Перейти к согласованию", "Continue to approval"), context.Cancel, true)));
            var approval =
                owner.Dialogs.ConfirmDetailedAsync(Pick($"Согласовать заказ № {id}?", $"Approve order #{id}?"));
            await preview;
            var answer = await approval;
            state.Text = answer switch
            {
                OverlayResult<bool>.Completed(true) => Pick($"Заказ № {id} согласован", $"Order #{id} approved"),
                OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed) => Pick(
                    "OwnerClosed · заказ снят с согласования", "OwnerClosed · Approval request removed"),
                _ => Pick("Согласование отменено", "Approval cancelled")
            };
            if (answer is not OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed) && nav.CanGoBack)
            {
                await nav.PopToAsync(root);
            }
        }));
    }
}
