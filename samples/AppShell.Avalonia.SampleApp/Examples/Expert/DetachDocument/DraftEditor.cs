namespace AppShell.Avalonia.SampleApp.Examples.Expert.DetachDocument;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class DraftEditor
{
    internal DraftEditor(AppShellSession session, bool detached)
    {
        var title = detached
            ? Pick("B  ·  Заказ № 42", "B  ·  Order 42")
            : Pick("A  ·  Заказ № 42", "A  ·  Order 42");
        var hint = detached
            ? Pick(
                "Измените текст. Нажмите «Закрыть окно» и выберите «Продолжить». Затем выделите слово и верните черновик в A.",
                "Edit the draft. Choose Close window, then Keep editing. Select a word and return the draft to A.")
            : Pick(
                "Измените текст, выделите слово и откройте документ в отдельном окне. При возврате проверьте текст и выделение.",
                "Edit the draft, select a word and detach the document. Check the text and selection when it returns.");
        var body = new StackPanel
        {
            Margin = new Thickness(14),
            Spacing = 10,
            Children =
            {
                new TextBlock
                {
                    Text = title,
                    FontWeight = FontWeight.SemiBold,
                    FontSize = 20,
                    Foreground = Brush.Parse("#3730A3")
                },
                new TextBlock
                {
                    Text = hint,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = Brush.Parse("#475569")
                },
                Input,
                Status,
                Actions
            }
        };
        var page = new ContentPage { Content = new ScrollViewer { Content = body } };
        var section = new ShellSection { Id = "order42", Header = title, Content = page, PageTransition = null };
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(page, false);
        AppShell.SetIsNavigationVisible(section, false);
        var shell = new AppShell
        {
            Session = session,
            IsAdaptive = false,
            HandleSystemBack = false,
            PageTransition = null,
            Items = { section },
            SelectedIndex = 0
        };
        Host = new AppShellOverlayHost { Session = session, Content = shell };
        Host.Resources["AppShell.Overlay.ConfirmLabel"] = Pick("Вернуть черновик", "Return draft");
        Host.Resources["AppShell.Overlay.CancelLabel"] = Pick("Продолжить", "Keep editing");
    }

    internal AppShellOverlayHost Host { get; }

    internal TextBox Input { get; } = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = 100,
        MaxHeight = 190
    };

    internal TextBlock Status { get; } = new()
    {
        TextWrapping = TextWrapping.Wrap,
        Foreground = Brush.Parse("#4338CA"),
        FontWeight = FontWeight.SemiBold
    };

    private StackPanel Actions { get; } = new() { Spacing = 8 };

    internal Button AddAction(string text, Action run, bool primary = false)
    {
        var button = new Button
        {
            Content = text,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary) button.Classes.Add("primary");
        button.Click += (_, _) => run();
        Actions.Children.Add(button);
        return button;
    }
}
