namespace AppShell.Avalonia.SampleApp.Examples.PanelLabs;

using static Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using Overlays.Hosting;
using Overlays.Results;
using global::Avalonia.Input;
using Shell = global::AppShell.Avalonia.Controls.AppShell;
using global::AppShell.Avalonia.Controls.Sections;
using Navigation.Session;
using Overlays.Dismissal;
using Overlays.Modals;
using static PanelUi;

internal static class PanelLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var session = new AppShellSession();
        var body = new StackPanel { Margin = new Thickness(18), Spacing = 14 };
        var page = new ContentPage { Content = new ScrollViewer { Content = body } };
        NavigationPage.SetHasNavigationBar(page, false);
        var section = new ShellSection { Id = "demo", Header = Pick("Пример", "Example"), Content = page };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(page, false);
        Shell.SetIsNavigationVisible(section, false);
        var shell = new Shell
            { IsAdaptive = false, HandleSystemBack = false, Session = session, Items = { section }, SelectedIndex = 0 };
        var host = new AppShellOverlayHost
        {
            Session = session,
            Content = shell,
            ApplySafeAreaPadding = false,
            MaxBottomSheetWidth = 480,
            BottomSheetHorizontalAlignment = HorizontalAlignment.Center
        };

        host.Resources["AppShell.Overlay.DismissLabel"] = Pick("Закрыть", "Close");
        host.Resources["AppShell.Overlay.DialogLabel"] = Pick("Диалог", "Dialog");
        host.Resources["AppShell.Overlay.BottomSheetLabel"] = Pick("Нижняя панель", "Bottom sheet");
        host.Resources["AppShell.Overlay.BottomSheetResizeLabel"] = Pick("Изменить высоту панели", "Resize sheet");
        var frame = new Border
        {
            Background = Brushes.White,
            BorderBrush = Brush.Parse("#D9DEEF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = host }
        };
        Control content = frame;

        switch (id)
        {
            case RecipeId.Filters:
            case RecipeId.Grip:
            case RecipeId.SheetStops:
            case RecipeId.SheetWidth:
                content = SheetLab.Create(id, shell, host, body, frame);
                break;
            case RecipeId.Shortcut:
            case RecipeId.GestureSet:
            case RecipeId.AdaptiveAddress:
                ConfigureEditor(id, shell, host, body);
                break;
            case RecipeId.Anchor:
            case RecipeId.RowPopup:
            case RecipeId.LostAnchor:
            case RecipeId.PopupSwap:
                PopupLab.Configure(id, session, body);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }

        return new PanelLabView(session) { Child = content };
    }

    private static void ConfigureEditor(RecipeId id, Shell shell, AppShellOverlayHost host, StackPanel body)
    {
        var session = shell.Session!;
        var address = id == RecipeId.AdaptiveAddress;
        var title = address ? Pick("Адрес доставки", "Delivery address") : Pick("Название документа", "Document title");
        var value = Label(address ? Pick("Лесная улица, 24", "24 Forest Street") : Pick("План поездки", "Trip plan"),
            17);
        var status = Label(address
            ? Pick("Откройте редактор, измените адрес и сохраните его. Проверьте адрес после смены ширины.",
                "Open the editor, change the address and save it. Check the address after resizing.")
            : Pick("Измените название и закройте форму сочетанием клавиш. Затем повторите с сохранением.",
                "Edit the title and dismiss the form with a shortcut. Then edit again and save."));
        var hint = Label("");
        body.Children.Add(Heading(title));
        body.Children.Add(Preview(value));
        body.Children.Add(hint);

        async Task Edit(ModalPresentation placement)
        {
            var result = await session.Modals.ShowAsync<string, string>(value.Text ?? "", context =>
                Editor(context, title, hint.Text ?? ""), placement);
            if (result is OverlayResult<string>.Completed saved)
            {
                value.Text = saved.Value;
                status.Text = Pick("Изменения сохранены", "Changes saved");
            }
            else
            {
                status.Text = Pick("Изменения отменены", "Changes discarded");
            }
        }

        if (address)
        {
            var adaptive = new ModalPresentation.Adaptive(700, ModalPlacement.BottomSheet, ModalPlacement.Dialog);

            void UpdateHint() => hint.Text = Pick(
                $"Ширина {host.Bounds.Width:0} DIP. От 700 DIP откроется диалог, до 700 DIP — нижняя панель.",
                $"Width {host.Bounds.Width:0} DIP. A dialog opens at 700 DIP or wider, a sheet below that.");

            host.SizeChanged += (_, _) => UpdateHint();
            UpdateHint();
            var compact = new CheckBox { Content = Pick("Узкая область (420 DIP)", "Narrow preview (420 DIP)") };
            compact.IsCheckedChanged += (_, _) => host.MaxWidth =
                compact.IsChecked == true ? 420 : double.PositiveInfinity;
            body.Children.Add(compact);
            body.Children.Add(ActionButton(Pick("Изменить адрес", "Edit address"), () => Edit(adaptive),
                true));
        }
        else if (id == RecipeId.Shortcut)
        {
            shell.Dialogs.DismissOn = ModalDismissal.Shortcut | ModalDismissal.Back | ModalDismissal.CloseButton;
            shell.Dialogs.DismissGestures.Add(new KeyGesture(Key.W, KeyModifiers.Control));
            shell.Dialogs.DismissGestures.Add(new KeyGesture(Key.Enter, KeyModifiers.Control));
            hint.Text = Pick(
                "Откройте редактор, нажмите Escape, затем Ctrl+Enter. В приложении его также закрывает Ctrl+W.",
                "Open the editor, press Escape, then Ctrl+Enter. In the desktop app Ctrl+W also closes it.");
            body.Children.Add(ActionButton(Pick("Переименовать", "Rename"),
                () => Edit(ModalPresentation.Dialog), true));
        }
        else
        {
            shell.Dialogs.DismissOn = ModalDismissal.Escape | ModalDismissal.Back;
            shell.BottomSheets.DismissOn = ModalDismissal.Shortcut | ModalDismissal.Back;
            shell.BottomSheets.DismissGestures.Add(new KeyGesture(Key.W, KeyModifiers.Control));
            shell.BottomSheets.DismissGestures.Add(new KeyGesture(Key.F, KeyModifiers.Control | KeyModifiers.Shift));
            hint.Text = Pick(
                "Сначала закройте диалог по Escape. Затем откройте панель и сравните Escape с Ctrl+Shift+F или Ctrl+W.",
                "Close the dialog with Escape. Open the sheet and compare Escape with Ctrl+Shift+F or Ctrl+W.");
            body.Children.Add(ActionButton(Pick("Открыть диалог", "Open dialog"),
                () => Edit(ModalPresentation.Dialog), true));
            body.Children.Add(ActionButton(Pick("Открыть панель", "Open sheet"),
                () => Edit(ModalPresentation.BottomSheet)));
        }

        body.Children.Add(status);
    }
}
