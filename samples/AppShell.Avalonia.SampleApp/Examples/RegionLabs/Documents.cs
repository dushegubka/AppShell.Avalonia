namespace AppShell.Avalonia.SampleApp.Examples.RegionLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using static RegionLabsFactory;

internal static class Documents
{
    internal static Control Create(AppShellSession session, bool sharedBack)
    {
        var before = new NavigationRegion();
        var after = new NavigationRegion();
        var status = Note(sharedBack
            ? Pick("Выберите колонку для общего возврата.", "Choose a pane for Back.")
            : Pick("Откройте приложения в обеих колонках.", "Open attachments in both panes."));
        var columns = Columns(Host(before), Host(after));
        var initialized = false;
        columns.Loaded += async (_, _) =>
        {
            if (initialized) return;
            initialized = true;
            await before.ReplaceStackAsync(Version(before, Pick("Март", "March"), Pick("15 дней", "15 days")));
            await after.ReplaceStackAsync(Version(after, Pick("Апрель", "April"), Pick("30 дней", "30 days")));
            if (sharedBack)
            {
                await OpenAttachment(before);
                await OpenAttachment(after);
                after.Activate();
                status.Text = Pick("Активна правая область.", "Right pane is active.");
            }
        };
        Control toolbar = sharedBack
            ? ActionButton(Pick("Назад в активной области", "Back in active pane"), BackAsync, true)
            : Heading(Pick("Срок оплаты по договору", "Contract payment terms"));
        Control footer = sharedBack
            ? Stack(Columns(Activate(before, Pick("Слева", "Left")), Activate(after, Pick("Справа", "Right"))),
                ActionButton(Pick("Фоновая загрузка слева", "Load in background on the left"),
                    () => OpenAttachment(before, false)), status)
            : status;
        return Layout(toolbar, columns, footer);

        Button Activate(NavigationRegion region, string name) => ActionButton(name, () =>
        {
            region.Activate();
            status.Text = Pick($"{name} · область активна", $"{name} · active");
            return Task.CompletedTask;
        });

        async Task BackAsync()
        {
            var left = before.Current.CurrentContent;
            var right = after.Current.CurrentContent;
            await session.Navigation.GoBackAsync();
            status.Text = left != before.Current.CurrentContent ? Pick("Возврат слева", "Back on the left")
                : right != after.Current.CurrentContent ? Pick("Возврат справа", "Back on the right")
                : Pick("Обе версии открыты на первой странице.", "Both versions are on the first page.");
        }

        ShellPageRequest Version(NavigationRegion region, string month, string terms) =>
            new(Page(Stack(Heading(month), Note(terms),
                ActionButton(Pick("Вложение", "Attachment"), () => OpenAttachment(region), true))));

        Task OpenAttachment(NavigationRegion region, bool activate = true)
        {
            var first = region == before;
            var title = !activate ? Pick("Справка", "Note") :
                first ? Pick("Смета", "Estimate") : Pick("Расчёт", "Quote");
            var value = !activate ? Pick("Согласовано", "Approved") :
                first ? Pick("24 000 ₽", "24,000 ₽") : Pick("28 500 ₽", "28,500 ₽");
            var body = Stack(Heading(title), Note(value),
                ActionButton(Pick("Назад", "Back"), () => region.GoBackAsync()));
            return region.PushAsync(new ShellPageRequest(Page(body))
            {
                Options = new PageOptions { ActivateRegion = activate }
            });
        }
    }
}
