namespace AppShell.Avalonia.SampleApp.Examples.Expert.UnifiedWorkspace;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using static WorkspaceUi;

internal sealed class ReviewWindow : Window
{
    internal ReviewWindow(Shipment shipment, AppShellSession session)
    {
        Title = Pick("B  ·  Проверка маршрута", "B  ·  Route review");
        Width = 430;
        Height = 510;
        MinWidth = 300;
        MinHeight = 340;
        RequestedThemeVariant = ThemeVariant.Light;
        Destination = shipment.Destination;

        var reviewer = new TextBox
        {
            PlaceholderText = Pick("Имя проверяющего", "Reviewer name"), MaxLength = 48
        };
        var error = Label("");
        error.IsVisible = false;
        var approve = ActionButton(Pick("Подтвердить", "Approve"), () =>
        {
            if (string.IsNullOrWhiteSpace(reviewer.Text))
            {
                error.Text = Pick("Укажите имя проверяющего", "Enter a reviewer name");
                error.IsVisible = true;
                reviewer.Focus();
                return;
            }

            Reviewer = reviewer.Text.Trim();
            Close();
        }, true);

        var body = Stack(Label(Title!, 22, true),
            Card(Stack(Label($"#{shipment.Number}  ·  {shipment.Customer}", 18, true),
                Label(shipment.Cargo), Label(shipment.Summary), Label(Destination, 18, true))),
            Label(Pick("Проверьте груз и адрес. Ваше имя вернётся в окно A.",
                "Check the cargo and destination. Your name will return to window A.")),
            Label(Pick("Проверяющий", "Reviewer"), 14, true), reviewer, error, approve,
            ActionButton(Pick("Отмена", "Cancel"), Close));
        var shell = new AppShell
        {
            Session = session, IsAdaptive = false, HandleSystemBack = false, PageTransition = null
        };
        Section(shell, "review", Pick("Проверка", "Review"), Scroll(body), "M3 11 L9 17 21 4");
        AppShell.SetIsNavigationVisible((global::AppShell.Avalonia.Controls.Sections.ShellSection)shell.Items[0]!,
            false);
        shell.SelectedIndex = 0;
        Content = Surface(shell);
    }

    internal string Destination { get; }
    internal string? Reviewer { get; private set; }
}
