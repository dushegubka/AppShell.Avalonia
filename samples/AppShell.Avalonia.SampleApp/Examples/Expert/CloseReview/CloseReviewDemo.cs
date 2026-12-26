namespace AppShell.Avalonia.SampleApp.Examples.Expert.CloseReview;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.SampleApp.Examples.WindowLabs;
using static global::AppShell.Avalonia.SampleApp.Examples.WindowLabs.LabPane;

internal sealed class CloseReviewDemo : UserControl
{
    private readonly StackPanel _results = new() { Spacing = 6 };
    private readonly Button _open;
    private Window? _editor;
    private bool _leaving;

    internal CloseReviewDemo()
    {
        _open = ActionButton(Pick("Открыть редактор", "Open editor"), Open, true);
        _open.IsEnabled = OperatingSystem.IsWindows();
        Content = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                Guide(Pick("10 документов с несохранёнными изменениями", "10 documents with unsaved changes")),
                Label(Pick(
                    "Измените текст и закройте окно редактора. Выберите документы для сохранения. Каталог останется открытым.",
                    "Edit the text and close the editor window. Choose which documents to save. The catalog stays open.")),
                _open, _results
            }
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _leaving = true;
            _editor?.Close();
        };
    }

    private async void Open()
    {
        if (_editor is not null || TopLevel.GetTopLevel(this) is not Window owner) return;
        _leaving = false;
        _open.IsEnabled = false;
        _results.Children.Clear();
        await using var session = new AppShellSession();
        var title = Pick("Редактор документов", "Document editor");
        var pane = new LabPane(session, title);
        var review = new DocumentReview(pane);
        var window = new Window
        {
            Title = title, Width = 480, Height = 680, MinWidth = 320, MinHeight = 440,
            RequestedThemeVariant = ThemeVariant.Light, Content = pane.View,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        _editor = window;
        pane.Actions.Children.Add(ActionButton(Pick("Закрыть редактор", "Close editor"), window.Close, true));
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Closed += (_, _) => closed.TrySetResult();
        window.Closing += CheckClose;
        window.Show(owner);
        await closed.Task;
        _editor = null;
        _open.IsEnabled = true;
        if (_leaving) return;
        _results.Children.Add(Guide(Pick($"Сохранено: {review.Saved.Count} · Отброшено: {10 - review.Saved.Count}",
            $"Saved: {review.Saved.Count} · Discarded: {10 - review.Saved.Count}")));
        foreach (var (number, value) in review.Saved)
            _results.Children.Add(Label($"{number}   {value}"));

        async void CheckClose(object? sender, WindowClosingEventArgs args)
        {
            if (_leaving || args.Cancel) return;
            args.Cancel = true;
            if (await review.CanCloseAsync() && _editor == window)
            {
                window.Closing -= CheckClose;
                window.Close();
            }
        }
    }
}
