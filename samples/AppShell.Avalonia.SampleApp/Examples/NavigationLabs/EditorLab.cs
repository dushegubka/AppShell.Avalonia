namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class EditorLab : NavigationLab
{
    private readonly TextBlock _summary = Note(Pick("Проверить макеты", "Review mockups"));
    private Task? _saving;
    private int _writes;

    internal EditorLab(RecipeId id)
    {
        if (id == RecipeId.LeaveCheck)
        {
            var title = Pick("Смена", "Shift");
            AddSection("shift", title, Page(title,
                Note(Pick("Касса № 3 · смена открыта", "Register #3 · shift in progress")),
                ActionButton(Pick("Открыть смену", "Open shift"), OpenShift, true)));
            Status.Text = Pick("Проверьте выход до и после закрытия операций.",
                "Try leaving before and after closing the transactions.");
            return;
        }

        AddSection("drafts", Pick("Черновики", "Drafts"), Page(Pick("Черновики", "Drafts"), _summary,
            Note(Pick("Измените название черновика и попробуйте вернуться к списку.",
                "Edit the draft title and try to return to the list.")),
            ActionButton(Pick("Открыть редактор", "Open editor"), () => EditAsync(id), true)));
        Status.Text = id switch
        {
            RecipeId.AutosaveBack => Pick("Измените текст, запустите сохранение и сразу нажмите «Назад».",
                "Edit the draft, start saving and immediately press Back."),
            _ => Pick("Измените текст и нажмите «Назад», чтобы проверить защиту черновика.",
                "Edit the text and press Back to test the draft guard.")
        };
    }

    private Task OpenShift()
    {
        var complete = new CheckBox { Content = Pick("Все операции закрыты", "All transactions closed") };
        var page = Page(Pick("Смена", "Shift"),
            Note(Pick("Нажмите «Назад», пока есть открытые операции. Затем отметьте их закрытыми и повторите.",
                "Press Back with open transactions. Then tick the box and try again.")), complete, Back());

        async Task<bool> CheckAsync(CancellationToken token)
        {
            Status.Text = Pick("Ждём ответ сервера…", "Waiting for the server…");
            complete.IsEnabled = false;
            try
            {
                await Task.Delay(900, token);
                var allowed = complete.IsChecked == true;
                Status.Text = allowed
                    ? Pick("Сервер разрешил выход.", "The server approved the request.")
                    : Pick("Остались открытые операции.", "Some transactions are still open.");
                return allowed;
            }
            finally
            {
                complete.IsEnabled = true;
            }
        }

        AppShell.SetCanLeaveCommand(page, new DraftLeaveCommand(CheckAsync));
        return Open(page);
    }

    private Task EditAsync(RecipeId id)
    {
        var input = new TextBox { Text = _summary.Text, MaxLength = 100 };
        var save = ActionButton(Pick("Автосохранение", "Autosave"), () => SaveAsync(input.Text), true);
        var prompt = new StackPanel { IsVisible = false, Spacing = 6 };
        var back = Back();
        var editor = Page(Pick("Черновик", "Draft"), input, save, back, prompt);
        input.TextChanged += (_, _) =>
        {
            if (input.Text == _summary.Text)
                return;
            Status.Text = id == RecipeId.Guard
                ? Pick("Есть изменения. Нажмите «Назад» и выберите, оставить ли редактор открытым.",
                    "Unsaved changes. Press Back to decide whether to keep editing.")
                : Pick("Нажмите «Автосохранение», затем «Назад». Счётчик покажет число записей.",
                    "Press Autosave, then Back. Check the write count.");
        };
        save.IsVisible = id == RecipeId.AutosaveBack;

        async Task<bool> ConfirmAsync(CancellationToken token)
        {
            if (input.Text == _summary.Text)
                return true;

            var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            prompt.Children.Clear();
            prompt.Children.Add(Note(Pick("Выйти без сохранения?", "Leave without saving?")));
            prompt.Children.Add(ActionButton(Pick("Остаться", "Stay"),
                () => Task.FromResult(answer.TrySetResult(false)), true));
            prompt.Children.Add(ActionButton(Pick("Выйти", "Leave"), () => Task.FromResult(answer.TrySetResult(true))));
            prompt.IsVisible = true;
            back.IsVisible = false;
            Status.Text = Pick("«Остаться» вернёт вас к тексту. «Выйти» отменит правки.",
                "Stay to keep editing or Leave to discard changes.");
            input.IsEnabled = false;
            try
            {
                var leave = await answer.Task.WaitAsync(token);
                Status.Text = leave
                    ? Pick("Правки отменены. Исходный текст сохранён.",
                        "Changes discarded. The original text is intact.")
                    : Pick("Текст сохранён в редакторе. Нажмите «Назад» ещё раз, чтобы выйти.",
                        "Your edits are still here. Press Back again to leave.");
                return leave;
            }
            finally
            {
                input.IsEnabled = true;
                prompt.IsVisible = false;
                back.IsVisible = true;
            }
        }

        async ValueTask<bool> FlushAsync(CancellationToken token)
        {
            var revision = input.Text;
            await SaveAsync(revision).WaitAsync(token);
            if (revision == input.Text)
                return true;
            Status.Text = Pick("Есть более свежие правки. Нажмите «Назад» ещё раз.",
                "Newer edits are pending. Press Back again.");
            return false;
        }

        if (id == RecipeId.Guard)
        {
            AppShell.SetCanLeaveCommand(editor, new DraftLeaveCommand(ConfirmAsync));
            return Open(editor);
        }

        var content = new ShellPageContent(editor,
            CanLeaveAsync: FlushAsync);
        return Nav.PushAsync(new ShellPageRequest(content));
    }

    private async Task SaveAsync(string? revision)
    {
        while (_saving is { IsCompleted: false } current)
            await current;

        if (revision == _summary.Text)
        {
            Status.Text = Pick("Сохранено · записей", "Saved · writes") + $" {_writes}";
            return;
        }

        _saving = WriteAsync(revision);
        await _saving;
    }

    private async Task WriteAsync(string? revision)
    {
        Status.Text = Pick("Сохраняем изменения… Нажмите «Назад», чтобы дождаться записи.",
            "Saving changes… Press Back to wait for this write.");
        await Task.Delay(1300);
        _summary.Text = revision;
        Status.Text = Pick("Сохранено · записей", "Saved · writes") + $" {++_writes}";
    }
}
