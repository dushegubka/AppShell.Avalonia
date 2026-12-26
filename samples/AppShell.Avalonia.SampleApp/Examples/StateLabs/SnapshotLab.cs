namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using System.Text.Json;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.State;
using static global::AppShell.Avalonia.SampleApp.Examples.StateLabs.LabUi;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class SnapshotLab
{
    private readonly RecipeId _id;
    private readonly StateLab _lab;
    private readonly TextBlock _status;
    private readonly WorkspaceCodec _codec = new();
    private readonly Button _restore;
    private NavigationState<JsonElement>? _saved;

    internal SnapshotLab(RecipeId id, StateLab lab, TextBlock status)
    {
        _id = id;
        _lab = lab;
        _status = status;
        _status.Text = Pick("Откройте черновик, измените текст и сохраните снимок.",
            "Open the draft, edit it and save a snapshot.");
        _restore = Button(Pick("Восстановить", "Restore"), () => RunAsync(() => ReplayAsync(false)));
        _restore.IsEnabled = false;
        Actions = new WrapPanel
        {
            ItemSpacing = 6,
            LineSpacing = 6,
            Children =
            {
                Button(Pick("Сохранить", "Save"), () => RunAsync(CaptureAsync)),
                _restore
            }
        };
        if (id == RecipeId.StateMismatch)
        {
            Actions.Children.Add(Button(Pick("Проверить v1", "Try v1"), () => RunAsync(() => ReplayAsync(true))));
        }
    }

    internal WrapPanel Actions { get; }

    internal Control CreateHome(AppShellSession session)
    {
        var panel = Panel(Heading(Pick("Заметки", "Notes")),
            ActionButton(Pick("Открыть черновик", "Open draft"), async () =>
            {
                var result = await session.Navigation.PushAsync(AppShellPages.LabNote);
                if (result != NavigationResult.Completed)
                {
                    _status.Text = result.ToString();
                }
            }));
        if (_id == RecipeId.RestoreStacks)
        {
            panel.Children.Add(Label(Pick("Затем откройте вторую заметку во вкладке «Чтение».",
                "Then open another note in the Reader tab.")));
        }

        return panel;
    }

    internal static ShellSection CreateReader()
    {
        var reader = new NavigationRegion { RestorationKey = "reader" };
        var host = new NavigationPage { PageTransition = null };
        Shell.SetRegion(host, reader);
        var open = ActionButton(Pick("Открыть в области", "Open in region"),
            async () => await reader.PushAsync(AppShellPages.LabNote));
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Children = { open, host } };
        Grid.SetRow(host, 1);
        var section = new ShellSection
        {
            Id = "library",
            Header = Pick("Чтение", "Reader"),
            Content = new ContentPage { Content = layout },
            PageTransition = null
        };
        NavigationPage.SetHasNavigationBar(section, false);
        return section;
    }

    private async void RunAsync(Func<Task> action)
    {
        Actions.IsEnabled = false;
        try
        {
            await action();
        }
        catch (Exception error)
        {
            _status.Text = error.Message;
        }
        finally
        {
            Actions.IsEnabled = true;
        }
    }

    private async Task CaptureAsync()
    {
        var snapshot = await _lab.Session.CaptureAsync(_codec);
        var sections = snapshot.Sections;
        var hasDraft = sections["notes"].Any(page => page.RestoreKey == "lab.note");
        var hasReader = sections.TryGetValue("library", out var library) &&
                        library.Any(page => page.Regions?.ContainsKey("reader") == true);
        if (!hasDraft || _id == RecipeId.RestoreStacks && !hasReader)
        {
            _status.Text = !hasDraft
                ? Pick("Сначала откройте черновик в заметках.", "Open a draft in Notes first.")
                : Pick("Откройте заметку во вкладке «Чтение».", "Open a note in the Reader tab.");
            return;
        }

        var bytes = JsonSerializer.SerializeToUtf8Bytes(snapshot, WorkspaceJson.Default.Snapshot);
        _saved = JsonSerializer.Deserialize(bytes, WorkspaceJson.Default.Snapshot);
        _restore.IsEnabled = true;
        _status.Text = Pick($"Снимок v2 · {bytes.Length} байт. Измените текст и восстановите.",
            $"Snapshot v2 · {bytes.Length} bytes. Edit the text and restore.");
    }

    private async Task ReplayAsync(bool outdated)
    {
        if (_saved is not { } saved)
        {
            _status.Text = Pick("Сохраните снимок.", "Save a snapshot first.");
            return;
        }

        var session = await _lab.RestartAsync(CreateHome);
        var report = await session.RestoreAsync(outdated ? Downgrade(saved) : saved, _codec);
        _status.Text = report.VersionMismatch
            ? Pick($"Версии не совпали · {report.FailedKey} · v1 → v2. Открыта начальная страница.",
                $"Version mismatch · {report.FailedKey} · v1 → v2. Home is still open.")
            : report.Status == NavigationResult.Completed
                ? Pick("Снимок восстановлен в новой сессии.", "Snapshot restored in a fresh session.")
                : $"{report.Status} · {report.FailedSection} · {report.FailedRegion}";
    }

    private static NavigationState<JsonElement> Downgrade(NavigationState<JsonElement> snapshot)
    {
        var sections = snapshot.Sections.ToDictionary(pair => pair.Key, pair => pair.Value);
        sections["notes"] = sections["notes"].Select(page =>
            page.RestoreKey == "lab.note" ? page with { Version = 1 } : page).ToArray();
        return snapshot with { Sections = sections };
    }
}
