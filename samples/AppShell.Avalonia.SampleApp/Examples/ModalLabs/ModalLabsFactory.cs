namespace AppShell.Avalonia.SampleApp.Examples.ModalLabs;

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
            RecipeId.Members => Editor(session, Pick("Команда проекта", "Project team"),
                Pick("Летняя школа", "Summer school"), Pick("Новый проект", "New project"), DraftDialogs.Project),
            RecipeId.ChildDraft => Editor(session, Pick("Накладная № 45", "Waybill #45"),
                Pick("Лесная, 12", "12 Forest Street"), Pick("Открыть накладную", "Open waybill"),
                DraftDialogs.Waybill),
            RecipeId.BusyDialog => Editor(session, Pick("Заявка № 28", "Request #28"),
                Pick("Доставка оборудования", "Equipment delivery"), Pick("Изменить заявку", "Edit request"),
                GuardedDialogs.Request),
            RecipeId.DiscardDialog => Editor(session, Pick("Доставка", "Delivery"),
                Pick("Садовая, 7", "7 Garden Street"), Pick("Изменить адрес", "Edit address"), GuardedDialogs.Address),
            RecipeId.NestedChain => Editor(session, Pick("Закупка", "Procurement"),
                Pick("Поставщик не выбран", "No supplier selected"), Pick("Открыть заявку", "Open request"),
                SupplierDialogs.Request),
            RecipeId.ModalQueue => QueuedDialogs.Invoice(session),
            RecipeId.ParentVisible => Editor(session, Pick("Счёт № 117", "Invoice #117"),
                Pick("Ставка не выбрана", "No rate selected"), Pick("Открыть счёт", "Open invoice"),
                DraftDialogs.Invoice),
            RecipeId.PresentationFallback => Editor(session, Pick("Отгрузка", "Shipment"),
                Pick("Лесная, 12", "12 Forest Street"), Pick("Выбрать адрес", "Choose address"), DraftDialogs.Delivery,
                true),
            RecipeId.CancelWait => QueuedDialogs.Document(session),
            RecipeId.OwnerDialog => QueuedDialogs.Order(session),
            RecipeId.DependentLists => Editor(session, Pick("Самовывоз", "Pickup"),
                Pick("Пункт не выбран", "No location selected"), Pick("Выбрать пункт", "Choose location"),
                GuardedDialogs.Delivery),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        section.Content = Page(body);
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

    private static Control Editor(AppShellSession session, string title, string initial, string caption,
        Func<OverlayContext<string, string>, object> content, bool allowSheet = false)
    {
        var value = Label(initial);
        var state = Label(Pick("Изменения появятся здесь после сохранения.", "Saved changes will appear here."));
        var sheet = new CheckBox
        {
            Content = Pick("Открыть в нижней панели", "Open as a bottom sheet"), IsVisible = allowSheet,
            IsChecked = allowSheet
        };
        return Panel(title, value, sheet, Run(caption, async () =>
        {
            var placement = sheet.IsChecked == true ? ModalPresentation.BottomSheet : ModalPresentation.Dialog;
            var result = await session.Modals.ShowAsync<string, string>(value.Text!, content, placement);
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
