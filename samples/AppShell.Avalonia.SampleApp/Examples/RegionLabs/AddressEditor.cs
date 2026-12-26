namespace AppShell.Avalonia.SampleApp.Examples.RegionLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using static RegionLabsFactory;

internal static class AddressEditor
{
    internal static Control Create(AppShellSession session)
    {
        var address = Pick("Лесная, 4", "4 Forest St");
        var revision = 1;
        var loaded = revision;
        var field = new TextBox { Text = Pick("Лесная, 4, кв. 8", "4 Forest St, apt 8") };
        var snapshot = Note("");
        var status = Note(Pick(
            "Нажмите «Правка коллеги», затем «Сохранить». Для повторного конфликта поставьте флажок перед сохранением.",
            "Click Edit as colleague, then Save. To trigger a second conflict, check the box before saving."));
        var race = new CheckBox
            { Content = Note(Pick("Ещё одна правка во время диалога", "Another edit while the dialog is open")) };
        var editor = Stack(Heading(Pick("Адрес доставки", "Shipping address")), snapshot,
            Note(Pick("Ваша версия", "Your version")), field,
            ActionButton(Pick("Правка коллеги", "Edit as colleague"), ChangeRemote), race);
        editor.Children.Add(ActionButton(Pick("Сохранить", "Save"), SaveAsync, true));
        Update();
        return new ScrollViewer { Content = Stack(editor, status) };

        void Update() => snapshot.Text = Pick($"На сервере · версия {revision}\n{address}",
            $"Server · revision {revision}\n{address}");

        Task ChangeRemote()
        {
            revision++;
            address = Pick($"Садовая, {revision + 10}", $"{revision + 10} Garden St");
            Update();
            status.Text = Pick(
                "Нажмите «Сохранить» и сравните адреса. ОК оставит ваш вариант, отмена загрузит адрес коллеги.",
                "Click Save to compare. OK keeps your draft. Cancel loads the colleague’s version.");
            return Task.CompletedTask;
        }

        bool TrySave(int expected, string value)
        {
            if (expected != revision) return false;
            address = value;
            loaded = ++revision;
            Update();
            status.Text = Pick($"Сохранена версия {revision}.", $"Saved revision {revision}.");
            return true;
        }

        async Task SaveAsync()
        {
            var draft = field.Text?.Trim() ?? "";
            if (draft.Length == 0)
            {
                status.Text = Pick("Введите адрес.", "Enter an address.");
                return;
            }

            if (TrySave(loaded, draft)) return;
            editor.IsEnabled = false;
            try
            {
                var compared = revision;
                var decision = session.Dialogs.ConfirmAsync(
                    Pick($"На сервере: {address}\nВаш вариант: {draft}\n\nЗаменить адрес на сервере своим вариантом?",
                        $"Server: {address}\nYour draft: {draft}\n\nOverwrite the server address with your draft?"));
                if (race.IsChecked == true)
                {
                    race.IsChecked = false;
                    await ChangeRemote();
                }

                if (!await decision)
                {
                    field.Text = address;
                    loaded = revision;
                    status.Text = Pick("Загружена актуальная версия с сервера.",
                        "Loaded the latest address from the server.");
                }
                else if (!TrySave(compared, draft))
                {
                    status.Text = Pick("Адрес снова изменился. Черновик сохранён в поле. Сравните версии ещё раз.",
                        "The address changed again. Your draft is in the editor. Compare the versions again.");
                }
            }
            finally
            {
                editor.IsEnabled = true;
            }
        }
    }
}
