namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using Shell = global::AppShell.Avalonia.Controls.AppShell;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Layout;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using static ModalUi;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal static class ModalLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var session = new AppShellSession();
        var section = new ShellSection { Id = "forms", Header = Pick("Формы", "Forms"), PageTransition = null };
        var body = id switch
        {
            RecipeId.Confirm => Draft(session),
            RecipeId.Members => Editor(session, id, Pick("Команда проекта", "Project team"),
                Pick("Летняя школа", "Summer school"), Pick("Новый проект", "New project"), DraftDialogs.Project),
            RecipeId.ChildDraft => Editor(session, id, Pick("Накладная № 45", "Waybill #45"),
                Pick("Лесная, 12", "12 Forest Street"), Pick("Открыть накладную", "Open waybill"),
                DraftDialogs.Waybill),
            RecipeId.BusyDialog => Editor(session, id, Pick("Заявка № 28", "Request #28"),
                Pick("Доставка оборудования", "Equipment delivery"), Pick("Изменить заявку", "Edit request"),
                GuardedDialogs.Request),
            RecipeId.DiscardDialog => Editor(session, id, Pick("Доставка", "Delivery"),
                Pick("Садовая, 7", "7 Garden Street"), Pick("Изменить адрес", "Edit address"), GuardedDialogs.Address),
            RecipeId.NestedChain => Editor(session, id, Pick("Закупка", "Procurement"),
                Pick("Поставщик не выбран", "No supplier selected"), Pick("Открыть заявку", "Open request"),
                SupplierDialogs.Request),
            RecipeId.ModalQueue => QueuedDialogs.Invoice(session),
            RecipeId.ParentVisible => Editor(session, id, Pick("Счёт № 117", "Invoice #117"),
                Pick("Ставка не выбрана", "No rate selected"), Pick("Открыть счёт", "Open invoice"),
                DraftDialogs.Invoice),
            RecipeId.PresentationFallback => Editor(session, id, Pick("Отгрузка", "Shipment"),
                Pick("Лесная, 12", "12 Forest Street"), Pick("Выбрать адрес", "Choose address"), DraftDialogs.Delivery),
            RecipeId.CancelWait => QueuedDialogs.Document(session),
            RecipeId.OwnerDialog => QueuedDialogs.Order(session),
            RecipeId.DependentLists => Editor(session, id, Pick("Самовывоз", "Pickup"),
                Pick("Пункт не выбран", "No location selected"), Pick("Выбрать пункт", "Choose location"),
                GuardedDialogs.Delivery),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        var steps = Label(Instructions(id));
        steps.FontWeight = FontWeight.Medium;
        steps.Margin = new Thickness(18, 14, 18, 0);
        steps.MaxWidth = 480;
        var workspace = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        Grid.SetRow(body, 1);
        workspace.Children.Add(steps);
        workspace.Children.Add(body);
        section.Content = Page(workspace);
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, false);
        var shell = new Shell
            { IsAdaptive = false, Session = session, HandleSystemBack = false, Items = { section }, SelectedIndex = 0 };
        var host = new AppShellOverlayHost
        {
            Session = session,
            Content = shell,
            MaxPendingModals = 1,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };
        host.Resources["AppShell.Overlay.ConfirmLabel"] = Pick("Подтвердить", "Confirm");
        host.Resources["AppShell.Overlay.CancelLabel"] = Pick("Отмена", "Cancel");
        host.Resources["AppShell.Overlay.DismissLabel"] = Pick("Закрыть", "Dismiss");
        host.Resources["AppShell.Overlay.DialogLabel"] = Pick("Диалог", "Dialog");
        host.Resources["AppShell.Overlay.BottomSheetLabel"] = Pick("Нижняя панель", "Bottom sheet");
        return new ModalLabView(session)
        {
            Background = Brush.Parse("#F2F4FF"),
            Child = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = host },
            ClipToBounds = true
        };
    }

    private static string Instructions(RecipeId id) => id switch
    {
        RecipeId.Confirm => Pick(
            "Нажмите «Удалить» и отмените действие. Повторите с подтверждением, затем восстановите черновик.",
            "Press Delete and cancel. Try again, confirm the deletion, then restore the draft."),
        RecipeId.Members => Pick(
            "Введите название проекта. Выберите участников, примените состав и создайте проект. При отмене выбора команда сохранится.",
            "Enter a project name. Choose members, apply the selection, then create the project. Cancelling the picker keeps the previous team."),
        RecipeId.ChildDraft => Pick(
            "Откройте накладную и смените адрес. Сверьте три позиции после возврата, затем сохраните накладную.",
            "Open the waybill and change the address. Check the three items when you return, then save."),
        RecipeId.BusyDialog => Pick(
            "Измените заявку и нажмите «Сохранить». В течение четырёх секунд попробуйте закрыть окно. После записи оно закроется само.",
            "Edit the request and save it. Try closing the form within four seconds. It closes automatically when the save finishes."),
        RecipeId.DiscardDialog => Pick(
            "Измените адрес и нажмите «Закрыть». Откажитесь от сброса, проверьте введённый текст и сохраните его.",
            "Change the address and press Close. Cancel the discard prompt, check your edits and save them."),
        RecipeId.NestedChain => Pick(
            "В заявке откройте справочник. Добавьте поставщика, выберите его и сохраните заявку.",
            "Open the supplier directory from the request. Add a supplier, select it and save the request."),
        RecipeId.ModalQueue => Pick(
            "Запросите печать и отправку копии в открытой накладной. Закройте её и ответьте на вопрос о печати. Копию можно отправить вручную.",
            "Request printing and a copy in the open waybill. Close it and answer the print prompt. You can then send a copy manually."),
        RecipeId.ParentVisible => Pick(
            "Измените сумму и выберите ставку. Счёт останется видимым за списком ставок. Сохраните выбор.",
            "Change the amount and choose a rate. The invoice stays visible behind the rate picker. Save your selection."),
        RecipeId.PresentationFallback => Pick(
            "Откройте адресную книгу из нижней панели, выберите адрес и проверьте число попыток. Снимите флажок и повторите в диалоге.",
            "Open the address book from the bottom sheet, choose an address and check the number of attempts. Clear the checkbox and repeat in a dialog."),
        RecipeId.CancelWait => Pick(
            "Удалите документ и закройте просмотр. Вопрос об отправке исчезнет из очереди. Повторите без удаления и подтвердите отправку.",
            "Delete the document and close the preview. The send prompt leaves the queue. Try again without deleting and confirm sending."),
        RecipeId.OwnerDialog => Pick(
            "Удалите открытую карточку заказа, пока согласование в очереди. Затем откройте её снова и перейдите к согласованию.",
            "Remove the order page while approval is queued. Open it again and continue to approval."),
        RecipeId.DependentLists => Pick(
            "Выберите город и сразу смените его. Через две секунды выберите пункт выдачи. Попробуйте также закрыть форму во время загрузки.",
            "Choose a city and immediately switch cities. After two seconds, select a pickup location. Also try closing the form while loading."),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    internal static ContentPage Page(Control body)
    {
        var page = new ContentPage { Content = body };
        NavigationPage.SetHasNavigationBar(page, false);
        Shell.SetIsNavigationVisible(page, false);
        return page;
    }

    private static Control Draft(AppShellSession session)
    {
        var title = Pick("Черновик · План командировки", "Draft · Business trip plan");
        var status = Label(title);
        var action = MakeButton(Pick("Удалить", "Delete"), true);
        var deleted = false;
        action.Click += async (_, _) =>
        {
            action.IsEnabled = false;
            if (deleted || await session.Dialogs.ConfirmAsync(Pick("Удалить черновик «План командировки»?",
                    "Delete the business trip plan draft?")))
            {
                deleted = !deleted;
                status.Text = deleted ? Pick("Черновик удалён", "Draft deleted") : title;
                action.Content = deleted ? Pick("Восстановить", "Restore") : Pick("Удалить", "Delete");
            }

            action.IsEnabled = true;
        };
        return Panel(Pick("Черновики", "Drafts"), status, action);
    }

    private static Control Editor(AppShellSession session, RecipeId id, string title, string initial, string caption,
        Func<OverlayContext<string, string>, object> content)
    {
        var value = Label(initial);
        var state = Label("");
        state.IsVisible = false;
        var allowSheet = id == RecipeId.PresentationFallback;
        var sheet = new CheckBox
        {
            Content = Pick("Открыть в нижней панели", "Open as a bottom sheet"), IsVisible = allowSheet,
            IsChecked = allowSheet
        };
        return Panel(title, value, sheet, Run(caption, async () =>
        {
            var placement = sheet.IsChecked == true ? ModalPresentation.BottomSheet : ModalPresentation.Dialog;
            var input = id == RecipeId.Members ? initial : value.Text!;
            var result = await session.Modals.ShowAsync<string, string>(input, content, placement);
            state.IsVisible = true;
            if (result is OverlayResult<string>.Completed answer)
            {
                value.Text = answer.Value;
                state.Text = Pick("Сохранено", "Saved");
            }
            else
            {
                state.Text = Pick("Изменения не сохранены", "Changes discarded");
            }
        }), state);
    }
}
